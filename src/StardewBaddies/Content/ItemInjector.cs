using Microsoft.Xna.Framework.Graphics;
using StardewBaddies.Core.Rewards;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Weapons;

namespace StardewBaddies.Content;

/// <summary>
/// Adds the reward items, their crafting recipes and the recipe letters to the game data. Item art comes from
/// assets/sprites (copied from artwork/exports at build) and falls back to assets/placeholders until it's delivered.
/// </summary>
internal sealed class ItemInjector
{
    public const string TexturePrefix = "Mods/" + Ids.Prefix + "/Items/";

    private readonly IModHelper helper;
    private readonly RewardRegistry rewards;

    public ItemInjector(IModHelper helper, RewardRegistry rewards)
    {
        this.helper = helper;
        this.rewards = rewards;
    }

    public void Register() => helper.Events.Content.AssetRequested += OnAssetRequested;

    /// <summary>The art file to load for a sprite name: delivered art first, then the placeholder.</summary>
    public string? SpriteFile(string sprite)
    {
        foreach (string folder in new[] { "sprites", "placeholders" })
            if (File.Exists(Path.Combine(helper.DirectoryPath, "assets", folder, sprite + ".png")))
                return $"assets/{folder}/{sprite}.png";
        return null;
    }

    /// <summary>Logs every reward item whose art the game can't load, with the reason, so a bad pack shows up in the SMAPI log.</summary>
    public void CheckArt(IMonitor monitor)
    {
        var broken = new List<string>();
        foreach (var i in rewards.Items)
        {
            string id = RewardRegistry.QualifiedId(i);
            var data = StardewValley.ItemRegistry.GetData(id);
            if (data == null)
                broken.Add($"{id}: the game has no data for it");
            else if (SpriteFile(i.Sprite) == null)
                broken.Add($"{id}: no assets/sprites/{i.Sprite}.png or assets/placeholders/{i.Sprite}.png in the mod folder");
            else if (data.GetTexture() == data.ItemType.GetErrorTexture())
                broken.Add($"{id}: texture {data.TextureName} didn't load (see the error above)");
        }
        if (broken.Count > 0)
            monitor.Log($"{broken.Count} reward item(s) have no art:\n  " + string.Join("\n  ", broken), LogLevel.Error);
        else
            monitor.Log($"Reward art OK for {rewards.Items.Count()} items.", LogLevel.Trace);
    }

    private static string Texture(RewardItem item) => TexturePrefix + item.Sprite;

    /// <summary>
    /// The texture asset name for the boots, hats and furniture data, which the game stores as one line split on '/':
    /// a name with '/' in it would be cut down to "Mods". SMAPI treats '\' and '/' the same in asset names.
    /// </summary>
    public static string SlashFreeTexture(RewardItem item) => Texture(item).Replace('/', '\\');

    /// <summary>A text field for the '/'-separated data (boots, hats, furniture, recipes): a '/' would shift every later field.</summary>
    private static string Field(string text) => text.Replace('/', '∕');

    private string Name(RewardItem item, string field, string fallback)
    {
        var t = helper.Translation.Get($"item.{item.Key}.{field}");
        return t.HasValue() ? t.ToString() : fallback;
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        var name = e.NameWithoutLocale;
        if (name.BaseName.StartsWith(TexturePrefix, StringComparison.OrdinalIgnoreCase))
        {
            string sprite = name.BaseName[TexturePrefix.Length..];
            if (sprite.IndexOfAny(new[] { '/', '\\' }) < 0 && SpriteFile(sprite) is { } file)
                e.LoadFromModFile<Texture2D>(file, AssetLoadPriority.Exclusive);
            return;
        }

        if (name.IsEquivalentTo("Data/Objects"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, ObjectData>().Data;
                foreach (var i in rewards.Items.Where(i => i.Kind == RewardKind.Object))
                    data[RewardRegistry.ItemId(i)] = new ObjectData
                    {
                        Name = i.Name,
                        DisplayName = Name(i, "name", i.Name),
                        Description = Name(i, "description", i.Description),
                        Type = "Basic",
                        Category = StardewValley.Object.monsterLootCategory,
                        Price = i.Price,
                        Texture = Texture(i),
                        SpriteIndex = 0,
                    };
            });
        else if (name.IsEquivalentTo("Data/Weapons"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, WeaponData>().Data;
                foreach (var i in rewards.Items.Where(i => i.Kind == RewardKind.Weapon))
                    data[RewardRegistry.ItemId(i)] = new WeaponData
                    {
                        Name = i.Name,
                        DisplayName = Name(i, "name", i.Name),
                        Description = Name(i, "description", i.Description),
                        MinDamage = i.MinDamage,
                        MaxDamage = i.MaxDamage,
                        Knockback = i.Knockback,
                        Speed = i.Speed,
                        Precision = i.Precision,
                        Defense = i.WeaponDefense,
                        Type = i.WeaponType,
                        CritChance = i.CritChance,
                        CritMultiplier = i.CritMultiplier,
                        MineBaseLevel = -1, // never a random mine drop
                        MineMinLevel = -1,
                        CanBeLostOnDeath = false,
                        Texture = Texture(i),
                        SpriteIndex = 0,
                    };
            });
        else if (name.IsEquivalentTo("Data/Boots"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, string>().Data;
                foreach (var i in rewards.Items.Where(i => i.Kind == RewardKind.Boots))
                    data[RewardRegistry.ItemId(i)] = string.Join("/",
                        Field(i.Name), Field(Name(i, "description", i.Description)), i.Price, i.Defense, i.Immunity, i.BootsColor,
                        Field(Name(i, "name", i.Name)), @"Characters\Farmer\shoeColors", 0, SlashFreeTexture(i));
            });
        else if (name.IsEquivalentTo("Data/Hats"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, string>().Data;
                foreach (var i in rewards.Items.Where(i => i.Kind == RewardKind.Hat))
                    data[RewardRegistry.ItemId(i)] = string.Join("/",
                        Field(i.Name), Field(Name(i, "description", i.Description)), "false", "false", "", Field(Name(i, "name", i.Name)), 0, SlashFreeTexture(i));
            });
        else if (name.IsEquivalentTo("Data/Furniture"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, string>().Data;
                foreach (var i in rewards.Items.Where(i => i.Kind == RewardKind.Furniture))
                    data[RewardRegistry.ItemId(i)] = string.Join("/",
                        Field(i.Name), "painting", $"{i.Width} {i.Height}", $"{i.Width} {i.Height}", 1, i.Price, -1,
                        Field(Name(i, "name", i.Name)), 0, SlashFreeTexture(i), "true");
            });
        else if (name.IsEquivalentTo("Data/CraftingRecipes"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, string>().Data;
                foreach (var i in rewards.Items.Where(i => i.Recipe.Count > 0))
                    data[RewardRegistry.RecipeKey(i)] = string.Join("/",
                        RewardLoader.IngredientString(i, rewards.Keys, Ids.Prefix), "Home", RewardRegistry.QualifiedId(i) + " 1",
                        "false", "none", Field(Name(i, "name", i.Name)));
            });
        else if (name.IsEquivalentTo("Data/Mail"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, string>().Data;
                foreach (var set in rewards.Sets.Where(s => !string.IsNullOrWhiteSpace(s.Letter)))
                {
                    string list = string.Concat(set.Items.Where(i => i.Recipe.Count > 0).Select(i => $"- {Name(i, "name", i.Name)}^"));
                    data[RewardRegistry.MailKey(set)] = set.Letter.Replace("{{recipes}}", list);
                }
            });
    }
}
