using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Hl7.Core
{
    /// <summary>
    /// Segment, field and component names. Loaded from a tab-separated file:
    /// SEG code name | FLD SEG-n datatype name | CMP TYPE.n name. Lines starting with # are comments.
    /// </summary>
    public sealed class Hl7Dictionary
    {
        public const string V25ResourceName = "Hl7.Core.Data.hl7-v25.tsv";

        private readonly Dictionary<string, string> _segments = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _fields = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _types = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _components = new Dictionary<string, string>(StringComparer.Ordinal);

        private Hl7Dictionary() { }

        public static Hl7Dictionary LoadV25()
        {
            var asm = typeof(Hl7Dictionary).GetTypeInfo().Assembly;
            using (var stream = asm.GetManifestResourceStream(V25ResourceName))
            {
                if (stream == null)
                    throw new InvalidOperationException("Embedded resource missing: " + V25ResourceName);
                using (var reader = new StreamReader(stream))
                    return Parse(reader);
            }
        }

        public static Hl7Dictionary Parse(TextReader reader)
        {
            var d = new Hl7Dictionary();
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length == 0 || line[0] == '#')
                    continue;
                var cols = line.Split('\t');
                switch (cols[0])
                {
                    case "SEG" when cols.Length >= 3:
                        d._segments[cols[1]] = cols[2];
                        break;
                    case "FLD" when cols.Length >= 4:
                        d._types[cols[1]] = cols[2];
                        d._fields[cols[1]] = cols[3];
                        break;
                    case "CMP" when cols.Length >= 3:
                        d._components[cols[1]] = cols[2];
                        break;
                }
            }
            return d;
        }

        public string SegmentName(string segment) => Get(_segments, segment);

        public string FieldName(string segment, int field) => Get(_fields, segment + "-" + field);

        public string DataType(string segment, int field) => Get(_types, segment + "-" + field);

        public string ComponentName(string dataType, int component) =>
            dataType == null ? null : Get(_components, dataType + "." + component);

        /// <summary>"Patient Name – Family Name", "Patient Name", or the segment name for field 0. Null when unknown.</summary>
        public string Describe(Hl7Path path)
        {
            if (path == null)
                return null;
            if (path.Field == 0)
                return SegmentName(path.Segment);

            string field = FieldName(path.Segment, path.Field);
            if (field == null || path.Component == 0)
                return field;

            string component = ComponentName(DataType(path.Segment, path.Field), path.Component);
            return component == null ? field : field + " \u2013 " + component;
        }

        private static string Get(Dictionary<string, string> map, string key)
        {
            string value;
            return map.TryGetValue(key, out value) ? value : null;
        }
    }
}
