using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MitarashiDango.RoadAssetGenerator
{
    internal sealed class JsonWriter
    {
        private readonly StringBuilder text = new StringBuilder();
        private readonly Stack<bool> openContainerHasItems = new Stack<bool>();
        private bool nameWasWritten;

        public void BeginObject()
        {
            BeginValue();
            text.Append('{');
            openContainerHasItems.Push(false);
        }

        public void EndObject()
        {
            openContainerHasItems.Pop();
            text.Append('}');
        }

        public void BeginArray()
        {
            BeginValue();
            text.Append('[');
            openContainerHasItems.Push(false);
        }

        public void EndArray()
        {
            openContainerHasItems.Pop();
            text.Append(']');
        }

        public void Name(string name)
        {
            SeparateFromPreviousItem();
            AppendString(name);
            text.Append(':');
            nameWasWritten = true;
        }

        public void Value(string value)
        {
            BeginValue();
            AppendString(value);
        }

        public static string Format(float value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        public void Value(float value)
        {
            BeginValue();
            text.Append(Format(value));
        }

        public void Value(int value)
        {
            BeginValue();
            text.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        public void Value(bool value)
        {
            BeginValue();
            text.Append(value ? "true" : "false");
        }

        public void Property(string name, string value)
        {
            Name(name);
            Value(value);
        }

        public void Property(string name, float value)
        {
            Name(name);
            Value(value);
        }

        public void Property(string name, int value)
        {
            Name(name);
            Value(value);
        }

        public void Property(string name, bool value)
        {
            Name(name);
            Value(value);
        }

        public override string ToString()
        {
            return text.ToString();
        }

        private void BeginValue()
        {
            if (nameWasWritten)
            {
                nameWasWritten = false;
                return;
            }
            SeparateFromPreviousItem();
        }

        private void SeparateFromPreviousItem()
        {
            if (openContainerHasItems.Count == 0)
            {
                return;
            }
            if (openContainerHasItems.Pop())
            {
                text.Append(',');
            }
            openContainerHasItems.Push(true);
        }

        private void AppendString(string value)
        {
            text.Append('"');
            foreach (var character in value)
            {
                if (character == '"' || character == '\\')
                {
                    text.Append('\\').Append(character);
                }
                else if (character < ' ')
                {
                    text.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                }
                else
                {
                    text.Append(character);
                }
            }
            text.Append('"');
        }
    }
}
