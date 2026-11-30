namespace OuterBeyond {
    internal class patch_THGame : THGame {
        protected override void Initialize() {
            base.Initialize();
            Breach.Loader.PostLoad();
        }

        protected extern void orig_LoadContent();

        // Public due to publicizer
        public override void LoadContent()
        {
            orig_LoadContent();
            Breach.Loader.LoadContent();
        }

        protected override void UnloadContent()
        {
            base.UnloadContent();
            Breach.Loader.UnloadContent();
        }
    }
}