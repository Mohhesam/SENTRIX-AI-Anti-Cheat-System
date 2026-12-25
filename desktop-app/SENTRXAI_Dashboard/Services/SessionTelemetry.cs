using System.IO;
using System.Text;

namespace SENTRXAI_Dashboard.Services
{
    /// <summary>
    /// The game appends every session to one telemetry.csv. This remembers where
    /// the file ended before launch, so only the new session is sent to the model.
    /// </summary>
    public class SessionTelemetry
    {
        private readonly string path;
        private readonly long startOffset;

        private SessionTelemetry(string path, long startOffset)
        {
            this.path = path;
            this.startOffset = startOffset;
        }

        public static SessionTelemetry Begin(string path)
        {
            return new SessionTelemetry(path, File.Exists(path) ? new FileInfo(path).Length : 0);
        }

        /// <summary>Returns the header plus this session's rows, or null if there are none.</summary>
        public string ReadNewRows()
        {
            if (!File.Exists(path)) return null;

            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                string header;
                using (var reader = new StreamReader(stream, Encoding.UTF8, true, 1024, true))
                    header = reader.ReadLine();
                if (string.IsNullOrEmpty(header)) return null;

                // A shorter file means it was replaced, so all of it is new.
                bool wholeFile = startOffset == 0 || stream.Length < startOffset;
                stream.Position = wholeFile ? 0 : startOffset;

                string rows;
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                    rows = reader.ReadToEnd();

                if (wholeFile)
                {
                    int firstLineEnd = rows.IndexOf('\n');
                    rows = firstLineEnd < 0 ? "" : rows.Substring(firstLineEnd + 1);
                }

                rows = rows.Trim();
                return rows.Length == 0 ? null : header.Trim() + "\n" + rows + "\n";
            }
        }
    }
}
