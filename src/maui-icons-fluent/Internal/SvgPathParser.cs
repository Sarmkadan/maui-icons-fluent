using System.Globalization;

namespace MauiIcons.Fluent.Internal;

/// <summary>
/// Parses the <c>d</c> attribute of an SVG path into absolute <see cref="PathCommand"/> values.
/// <para>
/// Supports <c>M L H V C S Q T A Z</c> in both absolute and relative form, with implicit
/// repetition. Relative coordinates are resolved against the current point, S and T reflect the
/// previous control point, and elliptical arcs are converted to cubic Bézier segments of at most
/// 90 degrees each. Arcs are never emitted as a separate opcode.
/// </para>
/// </summary>
public static class SvgPathParser
{
    private const string CommandLetters = "MmLlHhVvCcSsQqTtAaZz";

    /// <summary>
    /// Parses an SVG path string into absolute commands.
    /// </summary>
    /// <param name="d">The path data, for example <c>M1 2 3 4</c> or <c>M10-5l.5.5a1 1 0 0 1 2 2z</c>.</param>
    /// <returns>The absolute commands in the order they appear in the path. Empty for an empty path.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="d"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">
    /// The path contains an unknown command, a malformed number or flag, or does not begin with <c>M</c>/<c>m</c>.
    /// The message includes the character index of the error.
    /// </exception>
    public static List<PathCommand> Parse(string d)
    {
        ArgumentNullException.ThrowIfNull(d);

        var commands = new List<PathCommand>();
        var scanner = new Scanner(d);

        char cmd = '\0';
        char prev = '\0';
        float curX = 0, curY = 0;
        float startX = 0, startY = 0;
        float ctrlX = 0, ctrlY = 0;

        while (true)
        {
            scanner.SkipSeparators();
            if (scanner.AtEnd)
            {
                break;
            }

            int index = scanner.Position;
            char c = scanner.Peek;

            if (CommandLetters.Contains(c))
            {
                if (commands.Count == 0 && c is not ('M' or 'm'))
                {
                    throw Malformed(index, $"Path must start with 'M' or 'm', found '{c}'");
                }

                cmd = c;
                scanner.Advance();
            }
            else if (!IsNumberStart(c))
            {
                throw Malformed(index, $"Unknown path command '{c}'");
            }
            else if (cmd is '\0' or 'Z' or 'z')
            {
                throw Malformed(index, "Expected a command letter before the number");
            }
            else
            {
                // Implicit repetition: extra pairs after M are LineTo, not another MoveTo.
                if (cmd == 'M')
                {
                    cmd = 'L';
                }
                else if (cmd == 'm')
                {
                    cmd = 'l';
                }
            }

            bool relative = char.IsLower(cmd);
            char op = char.ToUpperInvariant(cmd);

            switch (op)
            {
                case 'M':
                {
                    float x = Resolve(scanner.ReadNumber(), curX, relative);
                    float y = Resolve(scanner.ReadNumber(), curY, relative);
                    commands.Add(PathCommand.MoveTo(x, y));
                    curX = startX = x;
                    curY = startY = y;
                    break;
                }

                case 'L':
                {
                    float x = Resolve(scanner.ReadNumber(), curX, relative);
                    float y = Resolve(scanner.ReadNumber(), curY, relative);
                    commands.Add(PathCommand.LineTo(x, y));
                    curX = x;
                    curY = y;
                    break;
                }

                case 'H':
                {
                    float x = Resolve(scanner.ReadNumber(), curX, relative);
                    commands.Add(PathCommand.LineTo(x, curY));
                    curX = x;
                    break;
                }

                case 'V':
                {
                    float y = Resolve(scanner.ReadNumber(), curY, relative);
                    commands.Add(PathCommand.LineTo(curX, y));
                    curY = y;
                    break;
                }

                case 'C':
                {
                    float x1 = Resolve(scanner.ReadNumber(), curX, relative);
                    float y1 = Resolve(scanner.ReadNumber(), curY, relative);
                    float x2 = Resolve(scanner.ReadNumber(), curX, relative);
                    float y2 = Resolve(scanner.ReadNumber(), curY, relative);
                    float x = Resolve(scanner.ReadNumber(), curX, relative);
                    float y = Resolve(scanner.ReadNumber(), curY, relative);
                    commands.Add(PathCommand.CubicTo(x1, y1, x2, y2, x, y));
                    ctrlX = x2;
                    ctrlY = y2;
                    curX = x;
                    curY = y;
                    break;
                }

                case 'S':
                {
                    // The first control point mirrors the previous cubic's second control point,
                    // or is the current point when there is no previous cubic.
                    bool reflect = prev is 'C' or 'S';
                    float x1 = reflect ? 2 * curX - ctrlX : curX;
                    float y1 = reflect ? 2 * curY - ctrlY : curY;
                    float x2 = Resolve(scanner.ReadNumber(), curX, relative);
                    float y2 = Resolve(scanner.ReadNumber(), curY, relative);
                    float x = Resolve(scanner.ReadNumber(), curX, relative);
                    float y = Resolve(scanner.ReadNumber(), curY, relative);
                    commands.Add(PathCommand.CubicTo(x1, y1, x2, y2, x, y));
                    ctrlX = x2;
                    ctrlY = y2;
                    curX = x;
                    curY = y;
                    break;
                }

                case 'Q':
                {
                    float cx = Resolve(scanner.ReadNumber(), curX, relative);
                    float cy = Resolve(scanner.ReadNumber(), curY, relative);
                    float x = Resolve(scanner.ReadNumber(), curX, relative);
                    float y = Resolve(scanner.ReadNumber(), curY, relative);
                    commands.Add(PathCommand.QuadTo(cx, cy, x, y));
                    ctrlX = cx;
                    ctrlY = cy;
                    curX = x;
                    curY = y;
                    break;
                }

                case 'T':
                {
                    // The control point mirrors the previous quadratic's control point, or is the current point.
                    bool reflect = prev is 'Q' or 'T';
                    float cx = reflect ? 2 * curX - ctrlX : curX;
                    float cy = reflect ? 2 * curY - ctrlY : curY;
                    float x = Resolve(scanner.ReadNumber(), curX, relative);
                    float y = Resolve(scanner.ReadNumber(), curY, relative);
                    commands.Add(PathCommand.QuadTo(cx, cy, x, y));
                    ctrlX = cx;
                    ctrlY = cy;
                    curX = x;
                    curY = y;
                    break;
                }

                case 'A':
                {
                    float rx = scanner.ReadNumber();
                    float ry = scanner.ReadNumber();
                    float angle = scanner.ReadNumber();
                    bool largeArc = scanner.ReadFlag();
                    bool sweep = scanner.ReadFlag();
                    float x = Resolve(scanner.ReadNumber(), curX, relative);
                    float y = Resolve(scanner.ReadNumber(), curY, relative);
                    AppendArc(commands, curX, curY, rx, ry, angle, largeArc, sweep, x, y);
                    curX = x;
                    curY = y;
                    break;
                }

                case 'Z':
                {
                    commands.Add(PathCommand.Close());
                    curX = startX;
                    curY = startY;
                    break;
                }
            }

            prev = op;
        }

        return commands;
    }

    private static bool IsNumberStart(char c) =>
        c is (>= '0' and <= '9') or '+' or '-' or '.';

    private static float Resolve(float value, float origin, bool relative) =>
        relative ? value + origin : value;

    private static FormatException Malformed(int index, string message) =>
        new($"{message} at index {index}.");

    /// <summary>
    /// Converts an SVG elliptical arc (endpoint parameterization, SVG 1.1 F.6) into cubic Bézier
    /// commands. Each cubic spans at most 90 degrees of the ellipse.
    /// </summary>
    private static void AppendArc(
        List<PathCommand> commands,
        float x1f, float y1f,
        float rxf, float ryf,
        float angleDegrees,
        bool largeArc, bool sweep,
        float x2f, float y2f)
    {
        // F.6.2: identical endpoints mean the arc is omitted.
        if (x1f == x2f && y1f == y2f)
        {
            return;
        }

        // F.6.2: a zero radius degenerates to a straight line.
        double rx = Math.Abs(rxf);
        double ry = Math.Abs(ryf);
        if (rx == 0 || ry == 0)
        {
            commands.Add(PathCommand.LineTo(x2f, y2f));
            return;
        }

        double x1 = x1f, y1 = y1f, x2 = x2f, y2 = y2f;
        double phi = angleDegrees * Math.PI / 180.0;
        double cosPhi = Math.Cos(phi);
        double sinPhi = Math.Sin(phi);

        // F.6.5.1: midpoint in the rotated frame.
        double dx = (x1 - x2) / 2;
        double dy = (y1 - y2) / 2;
        double x1p = cosPhi * dx + sinPhi * dy;
        double y1p = -sinPhi * dx + cosPhi * dy;

        // F.6.6.2: enlarge radii that are too small to span the endpoints.
        double lambda = (x1p * x1p) / (rx * rx) + (y1p * y1p) / (ry * ry);
        if (lambda > 1)
        {
            double scale = Math.Sqrt(lambda);
            rx *= scale;
            ry *= scale;
        }

        // F.6.5.2: center in the rotated frame.
        double rx2 = rx * rx, ry2 = ry * ry;
        double x1p2 = x1p * x1p, y1p2 = y1p * y1p;
        double numerator = rx2 * ry2 - rx2 * y1p2 - ry2 * x1p2;
        double denominator = rx2 * y1p2 + ry2 * x1p2;
        double coef = Math.Sqrt(Math.Max(0, numerator / denominator));
        if (largeArc == sweep)
        {
            coef = -coef;
        }

        double cxp = coef * rx * y1p / ry;
        double cyp = -coef * ry * x1p / rx;

        // F.6.5.3: center in user space.
        double cx = cosPhi * cxp - sinPhi * cyp + (x1 + x2) / 2;
        double cy = sinPhi * cxp + cosPhi * cyp + (y1 + y2) / 2;

        // F.6.5.5 and F.6.5.6: start angle and sweep.
        double ux = (x1p - cxp) / rx, uy = (y1p - cyp) / ry;
        double vx = (-x1p - cxp) / rx, vy = (-y1p - cyp) / ry;
        double theta = VectorAngle(1, 0, ux, uy);
        double dTheta = VectorAngle(ux, uy, vx, vy);
        if (!sweep && dTheta > 0)
        {
            dTheta -= 2 * Math.PI;
        }
        else if (sweep && dTheta < 0)
        {
            dTheta += 2 * Math.PI;
        }

        // Each cubic covers at most 90 degrees; the small epsilon keeps an exact 90 from splitting.
        int segments = Math.Max(1, (int)Math.Ceiling(Math.Abs(dTheta) / (Math.PI / 2) - 1e-9));
        double delta = dTheta / segments;
        double alpha = 4.0 / 3.0 * Math.Tan(delta / 4);

        // Maps a point on the unit circle to user space (scale by radii, rotate, translate).
        (float, float) Map(double px, double py) =>
            ((float)(cx + rx * cosPhi * px - ry * sinPhi * py),
             (float)(cy + rx * sinPhi * px + ry * cosPhi * py));

        for (int i = 0; i < segments; i++)
        {
            double next = theta + delta;

            double cosA = Math.Cos(theta), sinA = Math.Sin(theta);
            double cosB = Math.Cos(next), sinB = Math.Sin(next);

            // Control points follow the circle's tangents, scaled by alpha.
            var (c1x, c1y) = Map(cosA - alpha * sinA, sinA + alpha * cosA);
            var (c2x, c2y) = Map(cosB + alpha * sinB, sinB - alpha * cosB);

            bool last = i == segments - 1;
            // Use the exact endpoint on the last segment so rounding does not accumulate.
            var (ex, ey) = last ? (x2f, y2f) : Map(cosB, sinB);

            commands.Add(PathCommand.CubicTo(c1x, c1y, c2x, c2y, ex, ey));
            theta = next;
        }
    }

    /// <summary>Signed angle from vector <c>u</c> to vector <c>v</c>, in radians within (-π, π].</summary>
    private static double VectorAngle(double ux, double uy, double vx, double vy)
    {
        double dot = ux * vx + uy * vy;
        double length = Math.Sqrt((ux * ux + uy * uy) * (vx * vx + vy * vy));
        double angle = Math.Acos(Math.Clamp(dot / length, -1, 1));
        return ux * vy - uy * vx < 0 ? -angle : angle;
    }

    /// <summary>
    /// Forward-only cursor over the path string. Separators are whitespace and commas.
    /// </summary>
    private ref struct Scanner
    {
        private readonly ReadOnlySpan<char> _s;
        private int _pos;

        public Scanner(string d)
        {
            _s = d.AsSpan();
            _pos = 0;
        }

        public readonly bool AtEnd => _pos >= _s.Length;

        public readonly int Position => _pos;

        public readonly char Peek => _s[_pos];

        public void Advance() => _pos++;

        /// <summary>Skips whitespace and commas between commands or arguments.</summary>
        public void SkipSeparators()
        {
            while (!AtEnd && (char.IsWhiteSpace(_s[_pos]) || _s[_pos] == ','))
            {
                _pos++;
            }
        }

        /// <summary>Skips whitespace, then at most one comma, then whitespace.</summary>
        private void SkipArgumentSeparator()
        {
            SkipWhitespace();
            if (!AtEnd && _s[_pos] == ',')
            {
                _pos++;
                SkipWhitespace();
            }
        }

        private void SkipWhitespace()
        {
            while (!AtEnd && char.IsWhiteSpace(_s[_pos]))
            {
                _pos++;
            }
        }

        /// <summary>
        /// Reads one number: optional sign, digits with an optional fraction, and an optional exponent.
        /// A second '.' or a following sign starts the next number, so <c>1.5.5</c> and <c>10-5</c> work.
        /// </summary>
        public float ReadNumber()
        {
            SkipArgumentSeparator();

            int start = _pos;
            if (!AtEnd && _s[_pos] is '+' or '-')
            {
                _pos++;
            }

            int digits = ReadDigits();
            if (!AtEnd && _s[_pos] == '.')
            {
                _pos++;
                digits += ReadDigits();
            }

            if (digits == 0)
            {
                throw Malformed(start, AtEnd ? "Expected a number at end of path" : $"Expected a number, found '{_s[start]}'");
            }

            if (!AtEnd && _s[_pos] is 'e' or 'E')
            {
                int exponentStart = _pos;
                _pos++;
                if (!AtEnd && _s[_pos] is '+' or '-')
                {
                    _pos++;
                }

                if (ReadDigits() == 0)
                {
                    throw Malformed(exponentStart, "Malformed number exponent");
                }
            }

            float value = float.Parse(_s.Slice(start, _pos - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            if (!float.IsFinite(value))
            {
                throw Malformed(start, "Number is out of range");
            }

            return value;
        }

        /// <summary>Reads one arc flag, which is a single <c>0</c> or <c>1</c> that may be unseparated.</summary>
        public bool ReadFlag()
        {
            SkipArgumentSeparator();
            if (AtEnd || _s[_pos] is not ('0' or '1'))
            {
                throw Malformed(_pos, "Expected arc flag '0' or '1'");
            }

            return _s[_pos++] == '1';
        }

        private int ReadDigits()
        {
            int count = 0;
            while (!AtEnd && _s[_pos] is >= '0' and <= '9')
            {
                _pos++;
                count++;
            }

            return count;
        }
    }
}
