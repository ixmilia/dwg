using System;
using System.IO;
using System.Text;
using System.Xml.Linq;

namespace IxMilia.Dwg.Generator
{
    public abstract class GeneratorBase
    {
        private string _outputDir;
        private StringBuilder _sb;
        private bool _writingFile;
        private int _indentationLevel;

        protected GeneratorBase(string outputDir)
        {
            _outputDir = outputDir;
            _sb = new StringBuilder();
        }

        public void CreateNewFile(string ns, params string[] usings)
        {
            if (_writingFile)
            {
                throw new Exception($"File is still being written.  Please call `{nameof(FinishFile)}()` first.");
            }

            _sb = new StringBuilder();
            _writingFile = true;
            _indentationLevel = 0;

            AppendLine("#nullable enable"); // generated code always requires this
            AppendLine();
            foreach (var u in usings)
            {
                AppendLine($"using {u};");
            }

            if (usings.Length > 0)
            {
                AppendLine();
            }

            AppendLine($"namespace {ns}");
            AppendLine("{");
        }

        public void IncreaseIndent()
        {
            _indentationLevel++;
        }

        public void DecreaseIndent()
        {
            _indentationLevel--;
        }

        public void AppendLine()
        {
            _sb.AppendLine();
        }

        public void AppendLine(string line)
        {
            var indentation = new string(' ', _indentationLevel * 4);
            _sb.Append(indentation);
            _sb.AppendLine(line);
        }

        public void FinishFile(string path)
        {
            AppendLine("}");
            var fullPath = Path.Combine(_outputDir, path);
            File.WriteAllText(fullPath, _sb.ToString());
            _sb = new StringBuilder();
            _writingFile = false;
        }

        // xml helpers
        public string? AttributeValue(XElement xml, string attributeName) => xml?.Attribute(attributeName)?.Value;
        public string AttributeValueNotNull(XElement xml, string attributeName) => AttributeValue(xml, attributeName) ?? throw new ArgumentNullException(attributeName);

        public string Accessibility(XElement xml, string defaultValue = "public") => AttributeValue(xml, "Accessibility") ?? defaultValue;

        public string? BaseClass(XElement xml) => AttributeValue(xml, "BaseClass");
        public string BinaryType(XElement xml) => AttributeValueNotNull(xml, "BinaryType");
        public int Code(XElement xml) => int.Parse(AttributeValueNotNull(xml, "Code"));
        public string? Comment(XElement xml) => AttributeValue(xml, "Comment");
        public string ConstructorAccessibility(XElement xml, string defaultValue = "public") => AttributeValue(xml, "ConstructorAccessibility") ?? defaultValue;
        public bool CustomReader(XElement xml) => bool.Parse(AttributeValue(xml, "CustomReader") ?? "false");
        public bool CustomOwner(XElement xml) => bool.Parse(AttributeValue(xml, "CustomOwner") ?? "false");
        public bool CustomWriter(XElement xml) => bool.Parse(AttributeValue(xml, "CustomWriter") ?? "false");
        public string DefaultValue(XElement xml) => AttributeValueNotNull(xml, "DefaultValue");
        public string From(XElement xml) => AttributeValueNotNull(xml, "From");
        public bool IsEntity(XElement xml) => bool.Parse(AttributeValue(xml, "IsEntity") ?? "false");
        public bool IsImplemented(XElement xml) => !bool.Parse(AttributeValue(xml, "NotImplemented") ?? "false");
        public string Mask(XElement xml) => AttributeValueNotNull(xml, "Mask");
        public string? Name(XElement xml) => AttributeValue(xml, "Name");
        public string? ReadCondition(XElement xml) => AttributeValue(xml, "ReadCondition");
        public string? ReadConverter(XElement xml) => AttributeValue(xml, "ReadConverter");
        public string? ReadCount(XElement xml) => AttributeValue(xml, "ReadCount");
        public string? ReaderArgument(XElement xml) => AttributeValue(xml, "ReaderArgument");
        public string? ShortName(XElement xml) => AttributeValue(xml, "ShortName");
        public bool SkipCreation(XElement xml) => bool.Parse(AttributeValue(xml, "SkipCreation") ?? "false");
        public bool SuppressConstructor(XElement xml) => bool.Parse(AttributeValue(xml, "SuppressConstructor") ?? "false");
        public string To(XElement xml) => AttributeValueNotNull(xml, "To");
        public string Type(XElement xml) => AttributeValueNotNull(xml, "Type");
        public string Value(XElement xml) => AttributeValueNotNull(xml, "Value");
        public string? WriteCondition(XElement xml) => AttributeValue(xml, "WriteCondition");
        public string? WriteConverter(XElement xml) => AttributeValue(xml, "WriteConverter");
        public string XDataConversion(XElement xml) => AttributeValue(xml, "XDataConversion") ?? ReadConverter(xml) ?? "{0}";

        public string ApplyReadConverter(XElement xml, string value)
        {
            var readConverter = ReadConverter(xml);
            if (!string.IsNullOrEmpty(readConverter))
            {
                value = string.Format(readConverter, value);
            }

            return value;
        }

        // versioning helpers
        public string? MinVersion(XElement xml) => AttributeValue(xml, "MinVersion");
        public string? MaxVersion(XElement xml) => AttributeValue(xml, "MaxVersion");
        public string? R2000BinaryType(XElement xml) => AttributeValue(xml, "R2000BinaryType");

        /// <summary>
        /// A duplicate element reads/writes an already-declared property at a different location in the stream (e.g., for a different file version).
        /// </summary>
        public bool IsDuplicate(XElement xml) => bool.Parse(AttributeValue(xml, "Duplicate") ?? "false");

        public string? VersionCondition(XElement xml)
        {
            var conditions = new System.Collections.Generic.List<string>();
            var minVersion = MinVersion(xml);
            if (minVersion is not null)
            {
                conditions.Add($"version >= DwgVersionId.{minVersion}");
            }

            var maxVersion = MaxVersion(xml);
            if (maxVersion is not null)
            {
                conditions.Add($"version <= DwgVersionId.{maxVersion}");
            }

            return conditions.Count == 0 ? null : string.Join(" && ", conditions);
        }

        public string? FullReadCondition(XElement xml) => CombineConditions(VersionCondition(xml), ReadCondition(xml));
        public string? FullWriteCondition(XElement xml) => CombineConditions(VersionCondition(xml), WriteCondition(xml));

        private static string? CombineConditions(string? first, string? second)
        {
            if (first is null)
            {
                return second;
            }

            if (second is null)
            {
                return first;
            }

            return $"({first}) && ({second})";
        }

        /// <summary>
        /// Returns the raw read expression, accounting for version-specific binary types.
        /// </summary>
        public string RawReadExpression(XElement xml, string? readerArgument = null)
        {
            var read = $"reader.Read_{BinaryType(xml)}({readerArgument})";
            var r2000BinaryType = R2000BinaryType(xml);
            if (r2000BinaryType is not null)
            {
                read = $"(version >= DwgVersionId.R2000 ? reader.Read_{r2000BinaryType}() : {read})";
            }

            return read;
        }

        /// <summary>
        /// Appends the statement(s) to write a value, accounting for version-specific binary types.
        /// </summary>
        public void AppendWriteStatement(XElement xml, string? value)
        {
            var r2000BinaryType = R2000BinaryType(xml);
            if (r2000BinaryType is null)
            {
                AppendLine($"writer.Write_{BinaryType(xml)}({value});");
                return;
            }

            AppendLine("if (version >= DwgVersionId.R2000)");
            AppendLine("{");
            AppendLine($"    writer.Write_{r2000BinaryType}({value});");
            AppendLine("}");
            AppendLine("else");
            AppendLine("{");
            AppendLine($"    writer.Write_{BinaryType(xml)}({value});");
            AppendLine("}");
        }

        public string? ApplyWriteConverter(XElement xml, string? value)
        {
            var writeConverter = WriteConverter(xml);
            if (!string.IsNullOrEmpty(writeConverter))
            {
                value = string.Format(writeConverter, value);
            }

            return value;
        }

        public bool ReportPropertyAsNotNull(XElement property)
        {
            var nullableTypeName = AttributeValue(property, "Type");
            if (nullableTypeName is null)
            {
                return false;
            }

            switch (nullableTypeName)
            {
                case "DwgHandleReference":
                case "DwgMLineVertex":
                case "DwgPoint":
                case "Tuple<double, double>":
                case "byte":
                case "double":
                case "int":
                case "short":
                    switch (Name(property))
                    {
                        case "_entityHandleReferences":
                        case "_reactorHandleReferences":
                            return false;
                    }

                    return ReadCount(property) is not null; // new List<T>()
                case "byte[]":
                    return DefaultValue(property).StartsWith("new ");
                case "string":
                    return true;
                default:
                    return false;
            }
        }
    }
}
