using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using MergeTales.Core.Events;

namespace MergeTales.Core.Replay
{
    /// <summary>
    /// Captures published events as canonical text while a command runs. Reflection is used only
    /// on this diagnostic path so that new event types are covered without registration.
    /// </summary>
    internal sealed class ReplayEventTrace : IEventObserver
    {
        private readonly Dictionary<Type, FieldInfo[]> _fields = new Dictionary<Type, FieldInfo[]>();
        private readonly List<string> _events = new List<string>();

        public IReadOnlyList<string> Events => _events;

        public void Reset()
        {
            _events.Clear();
        }

        public void OnEvent<TEvent>(in TEvent evt)
            where TEvent : struct, IGameEvent
        {
            var sb = new StringBuilder(typeof(TEvent).Name);
            sb.Append('(');
            WriteFields(sb, evt);
            sb.Append(')');
            _events.Add(sb.ToString());
        }

        private void WriteFields(StringBuilder sb, object value)
        {
            FieldInfo[] fields = FieldsOf(value.GetType());
            for (int i = 0; i < fields.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(',');
                }

                sb.Append(fields[i].Name).Append('=');
                WriteValue(sb, fields[i].GetValue(value));
            }
        }

        private void WriteValue(StringBuilder sb, object value)
        {
            switch (value)
            {
                case null:
                    return;
                case string text:
                    sb.Append(text);
                    return;
                case Enum _:
                    sb.Append(Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture));
                    return;
                case IConvertible convertible:
                    sb.Append(convertible.ToString(CultureInfo.InvariantCulture));
                    return;
                default:
                    sb.Append('(');
                    WriteFields(sb, value);
                    sb.Append(')');
                    return;
            }
        }

        private FieldInfo[] FieldsOf(Type type)
        {
            if (!_fields.TryGetValue(type, out FieldInfo[] fields))
            {
                fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
                Array.Sort(fields, (a, b) => string.CompareOrdinal(a.Name, b.Name));
                _fields.Add(type, fields);
            }

            return fields;
        }
    }
}
