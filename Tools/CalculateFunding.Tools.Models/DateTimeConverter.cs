using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace YamlDotNet.Serialization.Converters
{
    public class DateTimeOffsetConverter : IYamlTypeConverter
    {

        public DateTimeOffsetConverter()
        {

        }

        public bool Accepts(Type type)
        {
            return type == typeof(DateTimeOffset);
        }

        public object ReadYaml(IParser parser, Type type)
        {
            var value = ((Scalar)parser.Current).Value;

            var dt = DateTimeOffset.ParseExact(value, "G", CultureInfo.InvariantCulture);

            parser.MoveNext();

            return dt;
        }

        /// <summary>
        /// Writes the specified object's state to a YAML emitter.
        /// </summary>
        /// <param name="emitter"><see cref="IEmitter"/> instance.</param>
        /// <param name="value">Value to write.</param>
        /// <param name="type"><see cref="Type"/> to convert.</param>
        /// <remarks>On serializing, the first format in the list is used.</remarks>
        public void WriteYaml(IEmitter emitter, object value, Type type)
        {
            var formatted = ((DateTimeOffset)value).ToString("G", CultureInfo.InvariantCulture); // Always take the first format of the list.

            emitter.Emit((ParsingEvent)new Scalar((string)null, (string)null, formatted, ScalarStyle.Any, true, false));
        }

    }
}
