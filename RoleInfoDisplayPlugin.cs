using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime;
using MiraAPI;
using MiraAPI.PluginLoading;
using Reactor;
using Reactor.Networking;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using System;
using TMPro;
using UnityEngine;

namespace RoleInfoDisplayMod;

[BepInPlugin(Id, "RoleInfoDisplay", Version)]
[BepInProcess("Among Us.exe")]
[BepInDependency(ReactorPlugin.Id)]
[BepInDependency(MiraApiPlugin.Id)]
[ReactorModFlags(ModFlags.None)]
public sealed class RoleInfoDisplayPlugin : BasePlugin, IMiraPlugin
{
    public const string Id = "com.washedbac.roleinfodisplay";
    public const string Version = "1.0.0";

    internal static BepInEx.Logging.ManualLogSource Log = null!;
    internal static TMP_FontAsset? DisplayFont;

    public Harmony Harmony { get; } = new(Id);
    public string OptionsTitleText => "Role Info Display";
    public ConfigFile GetConfigFile() => Config;

    public override void Load()
    {
        Log = base.Log;
        ReactorCredits.Register<RoleInfoDisplayPlugin>(ReactorCredits.AlwaysShow);
        Harmony.PatchAll();
        Log.LogInfo("RoleInfoDisplay loaded.");
    }
}
