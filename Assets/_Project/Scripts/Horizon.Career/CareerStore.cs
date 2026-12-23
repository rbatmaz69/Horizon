using System;
using System.IO;

namespace Horizon.Career
{
    /// <summary>
    /// The save file. It is written beside itself and then moved into place, and the one before is kept, so
    /// a phone that dies in the middle of it loses the last race and never the career.
    /// </summary>
    public sealed class CareerStore
    {
        public const string FileName = "career.json";

        private readonly string path;
        private readonly string spare;
        private readonly string draft;

        /// <summary>What went wrong last, for the log. Null when nothing did.</summary>
        public string Problem { get; private set; }

        public CareerStore(string folder)
        {
            path = Path.Combine(folder, FileName);
            spare = path + ".bak";
            draft = path + ".new";
        }

        /// <summary>The career on the disk, or a new one when there is none that can be read.</summary>
        public CareerState Load()
        {
            Problem = null;
            CareerState state = TryLoad(path);
            if (state != null)
            {
                return state;
            }

            bool there = File.Exists(path);
            state = TryLoad(spare);
            if (state != null)
            {
                Problem = there
                    ? "The career file could not be read; the copy before it was used."
                    : "The career file was missing; the copy before it was used.";
                return state;
            }

            if (there)
            {
                // Kept for whoever wants to look at it. The next save would otherwise write over it.
                Problem = "The career file could not be read and there was no copy. A new career begins.";
                Try(() => File.Copy(path, path + ".broken", true));
            }

            return new CareerState();
        }

        public bool Save(CareerState state)
        {
            Problem = null;
            return Try(() =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var stream = new FileStream(draft, FileMode.Create, FileAccess.Write))
                using (var writer = new StreamWriter(stream))
                {
                    writer.Write(state.Write());
                    writer.Flush();
                    stream.Flush(true);
                }

                // Only a file that reads back is worth keeping as the copy: a broken one would push the
                // last good career out.
                if (TryLoad(path) != null)
                {
                    File.Copy(path, spare, true);
                }

                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                File.Move(draft, path);
            });
        }

        private static CareerState TryLoad(string file)
        {
            try
            {
                return File.Exists(file) ? CareerState.Read(File.ReadAllText(file)) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private bool Try(Action act)
        {
            try
            {
                act();
                return true;
            }
            catch (Exception e)
            {
                Problem = e.Message;
                return false;
            }
        }
    }
}
