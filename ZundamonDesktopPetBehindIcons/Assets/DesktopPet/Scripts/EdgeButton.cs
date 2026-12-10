namespace ZundamonDesktopPet
{
    public sealed class EdgeButton
    {
        private bool _previous;

        public bool Rising(bool current)
        {
            var value = current && !_previous;
            _previous = current;
            return value;
        }

        public bool Falling(bool current)
        {
            var value = !current && _previous;
            _previous = current;
            return value;
        }
    }
}
