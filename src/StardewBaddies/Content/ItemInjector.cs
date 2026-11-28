using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.Objects;

namespace StardewBaddies.Content;

/// <summary>Adds the mod's items to the game data. Placeholder icons reuse vanilla sprites until the art batch lands.</summary>
internal sealed class ItemInjector
{
    private readonly IModHelper helper;

    public ItemInjector(IModHelper helper) => this.helper = helper;

    public void Register() => helper.Events.Content.AssetRequested += OnAssetRequested;

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
            return;
        var t = helper.Translation;
        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, ObjectData>().Data;
            data[Ids.MudmawCore] = new ObjectData
            {
                Name = "Mudmaw's Core",
                DisplayName = t.Get("item.mudmaw-core.name"),
                Description = t.Get("item.mudmaw-core.description"),
                Type = "Basic",
                Category = StardewValley.Object.monsterLootCategory,
                Price = 250,
                SpriteIndex = 766, // placeholder: slime
            };
            data[Ids.EliteEssence] = new ObjectData
            {
                Name = "Elite Essence",
                DisplayName = t.Get("item.elite-essence.name"),
                Description = t.Get("item.elite-essence.description"),
                Type = "Basic",
                Category = StardewValley.Object.monsterLootCategory,
                Price = 75,
                SpriteIndex = 769, // placeholder: void essence
            };
        });
    }
}
