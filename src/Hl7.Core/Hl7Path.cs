using System.Text;

namespace Hl7.Core
{
    /// <summary>
    /// A position inside a segment, e.g. PID-3[2].1. A level set to 0 is not shown:
    /// Field 0 is the segment name itself; Repetition/Component/Subcomponent are 0 when
    /// the value has no separator at that level.
    /// </summary>
    public sealed class Hl7Path
    {
        public Hl7Path(string segment, int field, int repetition, int component, int subcomponent)
        {
            Segment = segment;
            Field = field;
            Repetition = repetition;
            Component = component;
            Subcomponent = subcomponent;
        }

        public string Segment { get; }
        public int Field { get; }
        public int Repetition { get; }
        public int Component { get; }
        public int Subcomponent { get; }

        public override string ToString()
        {
            if (Field == 0)
                return Segment;

            var sb = new StringBuilder().Append(Segment).Append('-').Append(Field);
            if (Repetition > 0) sb.Append('[').Append(Repetition).Append(']');
            if (Component > 0) sb.Append('.').Append(Component);
            if (Subcomponent > 0) sb.Append('.').Append(Subcomponent);
            return sb.ToString();
        }
    }
}
