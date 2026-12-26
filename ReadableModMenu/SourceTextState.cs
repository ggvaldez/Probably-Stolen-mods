namespace ReadableModMenu
{
    internal sealed class SourceTextState
    {
        private string original;
        private string rendered;
        internal string Update(string current, string sourceLine)
        {
            if (current != rendered) original = current;
            rendered = sourceLine == null ? original : (original ?? "").TrimEnd() + "\n" + sourceLine;
            return rendered;
        }
        internal string Restore(string current) => current == rendered ? original : current;
    }
}
