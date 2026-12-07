namespace Game.Market.Logic
{
    /// <summary>Pause-menu toggles for this session.</summary>
    public sealed class PlayerOptions
    {
        public bool Sound = true;
        public bool Music = true;
        public bool ReducedMotion;
        /// <summary>VR seated play: the view is lifted to standing eye height.</summary>
        public bool Seated;
    }
}
