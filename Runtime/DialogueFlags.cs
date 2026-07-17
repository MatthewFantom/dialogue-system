using System.Collections.Generic;

namespace BabahWork.Dialogue
{
    public static class DialogueFlags
    {
        private static readonly Dictionary<string, bool> _flags = new Dictionary<string, bool>();

        public static bool Has(string key)
        {
            return _flags.TryGetValue(key, out bool val) && val;
        }

        public static void Set(string key, bool value = true)
        {
            _flags[key] = value;
        }

        public static void Clear()
        {
            _flags.Clear();
        }

        public static void Remove(string key)
        {
            _flags.Remove(key);
        }
    }
}
