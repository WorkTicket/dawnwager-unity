// Core's CampaignMeta loads CSV data through Unity's Resources. The server has no campaign, so this stub returns nothing.
namespace UnityEngine
{
    public class TextAsset { public string text = ""; }
    public static class Resources { public static T Load<T>(string path) where T : class => null; }
}
