using System.Collections.Generic;

namespace Hl7.Core
{
    // Columns are char indices within the segment's line; EndColumn is exclusive.

    public sealed class Hl7Message
    {
        public Hl7Message(Delimiters delimiters, IReadOnlyList<Hl7Segment> segments)
        {
            Delimiters = delimiters;
            Segments = segments;
        }

        public Delimiters Delimiters { get; }
        public IReadOnlyList<Hl7Segment> Segments { get; }
    }

    public sealed class Hl7Segment
    {
        public Hl7Segment(string name, int line, IReadOnlyList<Hl7Field> fields)
        {
            Name = name;
            Line = line;
            Fields = fields;
        }

        public string Name { get; }
        /// <summary>0-based line number in the document.</summary>
        public int Line { get; }
        /// <summary>Fields[0] is field 1 (for MSH, the field separator itself).</summary>
        public IReadOnlyList<Hl7Field> Fields { get; }
    }

    public sealed class Hl7Field
    {
        public Hl7Field(int number, int startColumn, int endColumn, string value, IReadOnlyList<Hl7Repetition> repetitions)
        {
            Number = number;
            StartColumn = startColumn;
            EndColumn = endColumn;
            Value = value;
            Repetitions = repetitions;
        }

        public int Number { get; }
        public int StartColumn { get; }
        public int EndColumn { get; }
        public string Value { get; }
        public IReadOnlyList<Hl7Repetition> Repetitions { get; }
    }

    public sealed class Hl7Repetition
    {
        public Hl7Repetition(int index, int startColumn, int endColumn, string value, IReadOnlyList<Hl7Component> components)
        {
            Index = index;
            StartColumn = startColumn;
            EndColumn = endColumn;
            Value = value;
            Components = components;
        }

        public int Index { get; }
        public int StartColumn { get; }
        public int EndColumn { get; }
        public string Value { get; }
        public IReadOnlyList<Hl7Component> Components { get; }
    }

    public sealed class Hl7Component
    {
        public Hl7Component(int index, int startColumn, int endColumn, string value)
        {
            Index = index;
            StartColumn = startColumn;
            EndColumn = endColumn;
            Value = value;
        }

        public int Index { get; }
        public int StartColumn { get; }
        public int EndColumn { get; }
        public string Value { get; }
    }
}
