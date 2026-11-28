using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace StardewBaddies.Content;

/// <summary>
/// Teaches a boss's recipes to everyone who was in the fight, the first time they beat it, and sends the letter the
/// next morning. Each player learns on their own game (farmhands get a message from the host).
/// </summary>
internal sealed class RewardService
{
    private const string MessageType = "BossKilled";

    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly RewardRegistry rewards;

    public RewardService(IModHelper helper, IMonitor monitor, RewardRegistry rewards)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.rewards = rewards;
    }

    public void Register()
    {
        helper.Events.Multiplayer.ModMessageReceived += OnMessage;
        helper.Events.GameLoop.DayStarted += (_, _) => CatchUp();
    }

    /// <summary>Host: a boss died in <paramref name="location"/>; every player there learns its recipes.</summary>
    public void OnBossKilled(string bossId, GameLocation location)
    {
        var others = new List<long>();
        foreach (Farmer f in location.farmers)
        {
            if (f.IsLocalPlayer)
                Learn(bossId, announce: true);
            else
                others.Add(f.UniqueMultiplayerID);
        }
        if (others.Count > 0)
            helper.Multiplayer.SendMessage(bossId, MessageType, new[] { Ids.Prefix }, others.ToArray());
    }

    private void OnMessage(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID == Ids.Prefix && e.Type == MessageType)
            Learn(e.ReadAs<string>(), announce: true);
    }

    /// <summary>
    /// Saves from before rewards existed (the host already beat Mudmaw), and recipes added by a later update: anyone
    /// with the kill flag gets every recipe of that boss.
    /// </summary>
    private void CatchUp()
    {
        foreach (var set in rewards.Sets)
        {
            bool killed = Game1.player.mailReceived.Contains(RewardRegistry.KilledFlag(set.Boss))
                || (Context.IsMainPlayer && Game1.player.modData.ContainsKey(Ids.KeyLastKill(set.Boss)));
            if (killed)
                Learn(set.Boss, announce: false);
        }
    }

    /// <summary>Adds the boss's recipes to the local player; the first time, also queues the letter for tomorrow.</summary>
    public void Learn(string bossId, bool announce)
    {
        var set = rewards.ForBoss(bossId);
        if (set == null)
            return;
        Farmer me = Game1.player;
        var learned = new List<string>();
        foreach (var item in set.Items.Where(i => i.Recipe.Count > 0))
            if (me.craftingRecipes.TryAdd(RewardRegistry.RecipeKey(item), 0))
                learned.Add(item.Name);

        string flag = RewardRegistry.KilledFlag(bossId);
        if (!me.mailReceived.Contains(flag))
        {
            me.mailReceived.Add(flag);
            string mail = RewardRegistry.MailKey(set);
            if (!me.mailbox.Contains(mail) && !me.mailForTomorrow.Contains(mail) && !me.mailReceived.Contains(mail))
            {
                // A kill from before this update: the letter is waiting today. A fresh kill: it comes tomorrow.
                if (announce)
                    me.mailForTomorrow.Add(mail);
                else
                    me.mailbox.Add(mail);
            }
        }

        if (learned.Count > 0)
        {
            if (announce)
                Game1.addHUDMessage(new HUDMessage($"New recipes: {string.Join(", ", learned)}", HUDMessage.newQuest_type));
            monitor.Log($"Learned {bossId} recipes: {string.Join(", ", learned)}.", LogLevel.Trace);
        }
    }
}
