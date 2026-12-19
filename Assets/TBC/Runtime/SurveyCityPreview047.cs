namespace TBC.Preview
{
    // Build 047: read-only hooks for the 047 City Look capture tool. No gameplay changes.
    public sealed partial class SurveyCityPreview
    {
        public SurveyClimate Climate047=>climate;
        public int LitPools047=>world!=null?world.Lit047:0;
        public string GraphicsLabel047=>visuals!=null?visuals.Label:"";
    }
}
