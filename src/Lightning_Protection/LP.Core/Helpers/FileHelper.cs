using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using LP.Core.Constants;

namespace LP.Core.Helpers
{
    public static class FileHelper
    {
        /// <summary>
        /// Reads a JSON file into a data contract; false with the reason when the file cannot be read or holds no object.
        /// </summary>
        public static bool TryReadJson<T>(string path, out T value, out string error) where T : class
        {
            value = null;
            error = null;

            try
            {
                var bytes = File.ReadAllBytes(path);

                using (var stream = new MemoryStream(bytes))
                {
                    var serializer = new DataContractJsonSerializer(typeof(T));
                    value = serializer.ReadObject(stream) as T;
                }

                if (value != null) return true;

                error = "the file is empty";
                return false;
            }
            catch (Exception ex)
                when (ex is SerializationException
                    || ex is IOException
                    || ex is UnauthorizedAccessException
                    || ex is ArgumentException
                    || ex is InvalidCastException)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Writes a data contract as indented JSON through a temporary file, so that a failed write never leaves a broken
        /// file; an existing file that cannot be read as the same contract is kept as a backup instead of being lost.
        /// Creates the folder when it is missing; throws on a failed write.
        /// </summary>
        public static void WriteJson<T>(string path, T value) where T : class
        {
            var directory = Path.GetDirectoryName(path);

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var tempPath = path + FileConstants.Extensions.Temporary;

            File.WriteAllText(tempPath, SerializeJson(value), new UTF8Encoding(false));

            if (File.Exists(path))
            {
                if (!TryReadJson<T>(path, out _, out _))
                    File.Copy(path, path + FileConstants.Extensions.Backup, true);

                File.Replace(tempPath, path, null);
            }
            else
            {
                File.Move(tempPath, path);
            }
        }

        public static string SerializeJson<T>(T value) where T : class
        {
            using (var stream = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, false, true, "  "))
                {
                    new DataContractJsonSerializer(typeof(T)).WriteObject(writer, value);
                }

                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }
    }
}
