using System;
using System.Collections;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.Roles;
using Reactor.Utilities;
using TMPro;
using UnityEngine;

namespace RoleInfoDisplayMod.Patches;

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
public static class RoleInfoDisplayPatch
{
    public static GameObject? Container;
    private static SpriteRenderer? _playerIcon;
    private static TextMeshPro? _roleText;
    private static bool _logged;
    private static PassiveButton? _badgeButton;
    private static Sprite? _whiteSprite;

    public static bool IsRoleInfoMenuOpen;
    private static string _cachedRoleName = string.Empty;
    private static Color _cachedRoleColor = Color.white;
    private static string _cachedRoleDesc = string.Empty;
    private static bool _hasCachedRole;
    internal static bool _introFinished;

    public static string StripColorTags(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        var result = System.Text.RegularExpressions.Regex.Replace(input, @"<color=.*?>", string.Empty);
        result = result.Replace("</color>", string.Empty);
        result = System.Text.RegularExpressions.Regex.Replace(result, @"\[[A-Fa-f0-9]{6}\]", string.Empty);
        result = result.Replace("[]", string.Empty);
        return result;
    }

    public static void Postfix()
    {
        try
        {
            if (AmongUsClient.Instance?.GameState != InnerNet.InnerNetClient.GameStates.Started
                || PlayerControl.LocalPlayer == null
                || PlayerControl.LocalPlayer.Data == null)
            {
                if (Container != null && Container.activeSelf) Container.SetActive(false);
                _hasCachedRole = false;
                _introFinished = false;
                return;
            }

            if (GameOptionsManager.Instance.currentGameOptions.GameMode != GameModes.Normal)
            {
                if (Container != null && Container.activeSelf) Container.SetActive(false);
                return;
            }

            if (!_introFinished)
            {
                if (Container != null && Container.activeSelf) Container.SetActive(false);
                return;
            }

            if (Container == null)
            {
                CreateContainer();
            }

            if (Container == null || _roleText == null)
            {
                return;
            }

            if (IsRoleInfoMenuOpen && RoleInfoMenuPatch.ActiveMenu == null)
            {
                IsRoleInfoMenuOpen = false;
            }

            var (name, color, _) = GetRoleInfo();
            if (_roleText.text != name)
            {
                _roleText.SetText(name);
            }

            _roleText.color = color;

            if (PlayerControl.LocalPlayer != null && _playerIcon?.material != null)
            {
                PlayerControl.LocalPlayer.SetPlayerMaterialColors(_playerIcon);
            }
            TryUpdatePlayerIconSprite();

            if (!Container.activeSelf)
            {
                Container.SetActive(true);
            }
        }
        catch (Exception e)
        {
            if (_logged)
            {
                return;
            }

            RoleInfoDisplayPlugin.Log.LogError($"[RID] {e}");
            _logged = true;
        }
    }

    private static void CreateContainer()
    {
        Container = new GameObject("RoleInfoDisplay_Badge");
        Container.transform.SetParent(HudManager.Instance.transform, false);
        Container.layer = 5;
        Container.transform.localPosition = new Vector3(-5.7f, 2.5f, -1f);
        Container.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

        var sortingGroup = Container.AddComponent<UnityEngine.Rendering.SortingGroup>();
        sortingGroup.sortingLayerName = "UI";
        sortingGroup.sortingOrder = 30000;

        var circleBgObj = new GameObject("CircleBackground");
        circleBgObj.transform.SetParent(Container.transform, false);
        circleBgObj.transform.localPosition = new Vector3(7.59f, -0.01f, 0.1f);
        circleBgObj.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
        circleBgObj.layer = 5;

        var bgSr = circleBgObj.AddComponent<SpriteRenderer>();
        bgSr.sortingOrder = 0;
        bgSr.color = new Color(0.18f, 0.18f, 0.18f, 1f);

        var mask = circleBgObj.AddComponent<SpriteMask>();
        mask.isCustomRangeActive = true;
        mask.backSortingOrder = 1;
        mask.frontSortingOrder = 10;

        var playerObj = new GameObject("PlayerIcon");
        playerObj.transform.SetParent(Container.transform, false);
        playerObj.transform.localPosition = new Vector3(7.59f, -0.12f, 0f);
        playerObj.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
        playerObj.layer = 5;
        _playerIcon = playerObj.AddComponent<SpriteRenderer>();
        _playerIcon.sortingOrder = 5;
        _playerIcon.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

        var uiLayerId = SortingLayer.NameToID("UI");
        mask.frontSortingLayerID = uiLayerId;
        mask.backSortingLayerID = uiLayerId;
        mask.frontSortingOrder = 10;
        mask.backSortingOrder = 1;
        mask.isCustomRangeActive = true;

        if (HatManager.Instance?.PlayerMaterial != null)
        {
            _playerIcon.material = HatManager.Instance.PlayerMaterial;
            PlayerMaterial.SetMaskLayerBasedOnLocalPlayer(_playerIcon, true);
        }

        if (_playerIcon.sprite == null)
        {
            _playerIcon.sprite = GetWhiteSprite();
        }

        var textObj = new GameObject("Text");
        textObj.transform.SetParent(Container.transform, false);
        textObj.transform.localPosition = new Vector3(7.59f, -0.25f, 0f);
        textObj.layer = 5;

        if (PlayerControl.LocalPlayer != null && _playerIcon?.material != null)
        {
            PlayerControl.LocalPlayer.SetPlayerMaterialColors(_playerIcon);
        }
        TryUpdatePlayerIconSprite();

        var circleSprite = FindCircleSprite();
        if (circleSprite != null)
        {
            bgSr.sprite = circleSprite;
            mask.sprite = circleSprite;
        }
        else
        {
            bgSr.color = new Color(0.1f, 0.1f, 0.1f, 0.5f);
            mask.sprite = GetWhiteSprite();
        }

        _roleText = textObj.AddComponent<TextMeshPro>();

        _roleText.fontSize = 1.6f;
        _roleText.alignment = TextAlignmentOptions.Center;

        var roleTextRenderer = _roleText.GetComponent<MeshRenderer>();
        if (roleTextRenderer != null)
        {
            roleTextRenderer.sortingLayerName = "UI";
            roleTextRenderer.sortingOrder = 30005;
        }

        var collider = Container.AddComponent<CircleCollider2D>();
        collider.radius = 0.35f;
        collider.offset = new Vector2(7.59f, -0.01f);

        _badgeButton = Container.AddComponent<PassiveButton>();
        _badgeButton.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        _badgeButton.OnClick.AddListener(new Action(OpenRoleInfoMenu));
        _badgeButton.OnMouseOver = new UnityEngine.Events.UnityEvent();
        _badgeButton.OnMouseOut = new UnityEngine.Events.UnityEvent();
        _badgeButton.OnMouseOver.AddListener(new Action(() =>
        {
            if (bgSr != null)
            {
                bgSr.color = new Color(0.28f, 0.28f, 0.28f, 1f);
            }
        }));
        _badgeButton.OnMouseOut.AddListener(new Action(() =>
        {
            if (bgSr != null)
            {
                bgSr.color = new Color(0.18f, 0.18f, 0.18f, 1f);
            }
        }));
    }

    private static Sprite? FindCircleSprite()
    {
        var allSprites = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Sprite>());
        if (allSprites == null)
        {
            return null;
        }

        foreach (var obj in allSprites)
        {
            if (obj == null)
            {
                continue;
            }

            var sprite = obj.TryCast<Sprite>();
            if (sprite?.name == null)
            {
                continue;
            }

            if (sprite.name == "ButtonBase" || sprite.name == "Circle" || sprite.name == "Highlighter"
                || sprite.name == "CircleMask" || sprite.name == "ChatBackground" || sprite.name == "SpeechBubble")
            {
                return sprite;
            }
        }

        return null;
    }

    internal static (string Name, Color Color, string Description) GetRoleInfo()
    {
        var player = PlayerControl.LocalPlayer;
        if (player == null || player.Data == null)
            return ("Unknown", Color.white, string.Empty);

        var role = player.Data.Role;
        if (role == null)
        {
            return _hasCachedRole ? (_cachedRoleName, _cachedRoleColor, _cachedRoleDesc) : ("Unknown", Color.white, string.Empty);
        }

        bool isDead = player.Data.IsDead;
        if (isDead && _hasCachedRole)
        {
            return (_cachedRoleName, _cachedRoleColor, _cachedRoleDesc);
        }

        string nameToCache;
        Color colorToCache;
        string descToCache = string.Empty;

        if (role is ICustomRole customRole)
        {
            nameToCache = string.IsNullOrWhiteSpace(customRole.RoleName) ? "Unknown" : customRole.RoleName;
            colorToCache = customRole.RoleColor;
            descToCache = customRole.RoleLongDescription ?? string.Empty;
        }
        else
        {
            nameToCache = role.name;
            if (string.IsNullOrWhiteSpace(nameToCache))
            {
                nameToCache = role.TeamType == RoleTeamTypes.Impostor ? "Impostor" : "Crewmate";
            }
            else
            {
                nameToCache = nameToCache.Replace("GhostRole", "").Replace("Role", "").Replace("(Clone)", "");
            }

            colorToCache = role.NameColor;
            if (colorToCache.a <= 0f)
            {
                colorToCache = role.TeamType == RoleTeamTypes.Impostor ? Palette.ImpostorRed : Palette.CrewmateBlue;
            }
        }

        _cachedRoleName = nameToCache;
        _cachedRoleColor = colorToCache;
        _cachedRoleDesc = descToCache;
        _hasCachedRole = true;

        return (_cachedRoleName, _cachedRoleColor, _cachedRoleDesc);
    }

    private static void OpenRoleInfoMenu()
    {
        if (MeetingHud.Instance != null || IsRoleInfoMenuOpen || PlayerControl.LocalPlayer == null)
        {
            return;
        }

        Coroutines.Start(OpenRoleMenuCoroutine());
    }

    private static IEnumerator OpenRoleMenuCoroutine()
    {
        while (ExileController.Instance != null)
        {
            yield return null;
        }

        try
        {
            if (Camera.main == null)
            {
                yield break;
            }

            ShapeshifterRole? ssRole = null;
            var found = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<ShapeshifterRole>());
            if (found != null)
            {
                foreach (var obj in found)
                {
                    var role = obj.TryCast<ShapeshifterRole>();
                    if (role?.ShapeshifterMenu == null)
                    {
                        continue;
                    }

                    ssRole = role;
                    break;
                }
            }

            if (ssRole?.ShapeshifterMenu == null)
            {
                RoleInfoDisplayPlugin.Log.LogWarning("[RID] Could not find ShapeshifterRole prefab to open tablet.");
                IsRoleInfoMenuOpen = false;
                yield break;
            }

            var menu = UnityEngine.Object.Instantiate(ssRole.ShapeshifterMenu, Camera.main.transform, false);
            menu.transform.localPosition = new Vector3(0f, 0f, -50f);

            IsRoleInfoMenuOpen = true;
            RoleInfoMenuPatch.ActiveMenu = menu;
            menu.Begin(null);
        }
        catch (Exception e)
        {
            RoleInfoDisplayPlugin.Log.LogError($"[RID] Failed to open menu: {e.Message}");
            IsRoleInfoMenuOpen = false;
        }
    }

    internal static Sprite GetWhiteSprite()
    {
        if (_whiteSprite != null)
        {
            return _whiteSprite;
        }

        var texture = new Texture2D(1, 1, TextureFormat.ARGB32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        _whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
        return _whiteSprite;
    }

    private static void TryUpdatePlayerIconSprite()
    {
        if (_playerIcon == null || PlayerControl.LocalPlayer?.cosmetics?.currentBodySprite?.BodySprite == null)
        {
            return;
        }

        var bodySprite = PlayerControl.LocalPlayer.cosmetics.currentBodySprite.BodySprite.sprite;
        if (bodySprite != null)
        {
            _playerIcon.sprite = bodySprite;
        }
    }
}

[HarmonyPatch(typeof(ShapeshifterMinigame), nameof(ShapeshifterMinigame.Begin))]
public static class RoleInfoMenuPatch
{
    public static ShapeshifterMinigame? ActiveMenu;

    public static bool Prefix(ShapeshifterMinigame __instance)
    {
        if (__instance != ActiveMenu)
        {
            return true;
        }

        try
        {
            if (RoleInfoDisplayPatch.Container != null)
            {
                RoleInfoDisplayPatch.Container.SetActive(false);
            }

            if (__instance.potentialVictims != null)
            {
                foreach (var victim in __instance.potentialVictims)
                {
                    if (victim != null)
                    {
                        victim.gameObject.SetActive(false);
                    }
                }
            }

            var existing = __instance.transform.Find("RoleInfoDisplay_Label");
            if (existing != null)
            {
                UnityEngine.Object.Destroy(existing.gameObject);
            }

            var (roleName, roleColor, roleDesc) = RoleInfoDisplayPatch.GetRoleInfo();

            foreach (var sr in __instance.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr == null)
                {
                    continue;
                }

                var name = sr.gameObject?.name?.ToLowerInvariant() ?? string.Empty;
                if (name.Contains("phone") || name.Contains("border") || name.Contains("frame")
                    || name.Contains("outer") || name.Contains("left") || name.Contains("right")
                    || name.Contains("top") || name.Contains("bottom") || name.Contains("bar"))
                {
                    sr.color = roleColor;
                }
            }

            var labelRoot = new GameObject("RoleInfoDisplay_Label");
            labelRoot.layer = 5;
            labelRoot.transform.SetParent(__instance.transform, false);
            labelRoot.transform.localPosition = new Vector3(0f, 0.3f, -5f);

            var labelSortingGroup = labelRoot.AddComponent<UnityEngine.Rendering.SortingGroup>();
            labelSortingGroup.sortingLayerName = "UI";
            labelSortingGroup.sortingOrder = 30000;

            TMP_FontAsset? fontToUse = null;
            var minigameText = __instance.GetComponentInChildren<TMP_Text>(true);
            if (minigameText != null && minigameText.font != null)
            {
                fontToUse = minigameText.font;
            }
            if (fontToUse == null)
            {
                var fallbackText = UnityEngine.Object.FindObjectOfType<TMP_Text>();
                if (fallbackText != null) fontToUse = fallbackText.font;
            }

            var nameObj = new GameObject("RoleName");
            nameObj.layer = 5;
            nameObj.transform.SetParent(labelRoot.transform, false);
            nameObj.transform.localPosition = new Vector3(0f, 0.6f, -1f);
            nameObj.transform.localScale = Vector3.one;

            var nameText = nameObj.AddComponent<TextMeshPro>();
            if (fontToUse != null) nameText.font = fontToUse;
            nameText.alignment = TextAlignmentOptions.Center;
            nameText.color = roleColor;
            nameText.fontSize = 9f;
            nameText.fontStyle = FontStyles.Bold;
            nameText.enableWordWrapping = false;
            nameText.rectTransform.sizeDelta = new Vector2(10f, 3f);
            nameText.text = roleName;
            var nameRenderer = nameObj.GetComponent<MeshRenderer>();
            if (nameRenderer != null)
            {
                nameRenderer.sortingLayerName = "UI";
                nameRenderer.sortingOrder = 700;
            }

            var dividerObj = new GameObject("Divider");
            dividerObj.layer = 5;
            dividerObj.transform.SetParent(labelRoot.transform, false);
            dividerObj.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            dividerObj.transform.localScale = new Vector3(5f, 0.04f, 1f);
            var dividerSr = dividerObj.AddComponent<SpriteRenderer>();
            dividerSr.sprite = RoleInfoDisplayPatch.GetWhiteSprite();
            dividerSr.color = new Color(roleColor.r, roleColor.g, roleColor.b, 0.5f);
            dividerSr.sortingOrder = 601;

            if (!string.IsNullOrEmpty(roleDesc))
            {
                var descObj = new GameObject("RoleDesc");
                descObj.layer = 5;
                descObj.transform.SetParent(labelRoot.transform, false);
                descObj.transform.localPosition = new Vector3(0f, -1.6f, -1f);
                descObj.transform.localScale = Vector3.one;

                var descText = descObj.AddComponent<TextMeshPro>();
                if (fontToUse != null) descText.font = fontToUse;
                descText.alignment = TextAlignmentOptions.Center;
                descText.color = Color.white;
                descText.fontSize = 3f;
                descText.fontStyle = FontStyles.Normal;
                descText.enableWordWrapping = true;
                descText.rectTransform.sizeDelta = new Vector2(8f, 3f);
                descText.text = RoleInfoDisplayPatch.StripColorTags(roleDesc);
                var descRenderer = descObj.GetComponent<MeshRenderer>();
                if (descRenderer != null)
                {
                    descRenderer.sortingLayerName = "UI";
                    descRenderer.sortingOrder = 700;
                }
            }

            try
            {
                var navList = new Il2CppSystem.Collections.Generic.List<UiElement>();
                ControllerManager.Instance?.OpenOverlayMenu(__instance.name, __instance.BackButton, __instance.DefaultButtonSelected, navList);
            }
            catch (Exception ex)
            {
                RoleInfoDisplayPlugin.Log.LogWarning($"[RID] overlay error: {ex.Message}");
            }
        }
        catch (Exception e)
        {
            RoleInfoDisplayPlugin.Log.LogError($"[RID] Menu patch error: {e.Message}");
        }

        return false;
    }
}

[HarmonyPatch]
public static class RoleInfoMenuClosePatch
{
    public static System.Reflection.MethodBase? TargetMethod()
    {
        return Array.Find(typeof(Minigame).GetMethods(), method => method.Name == "Close" && method.GetParameters().Length == 0);
    }

    public static void Postfix(Minigame __instance)
    {
        if (__instance != RoleInfoMenuPatch.ActiveMenu?.TryCast<Minigame>())
        {
            return;
        }

        RoleInfoDisplayPatch.IsRoleInfoMenuOpen = false;
        RoleInfoMenuPatch.ActiveMenu = null;
        if (PlayerControl.LocalPlayer != null)
        {
            PlayerControl.LocalPlayer.moveable = true;
        }

        try
        {
            if (RoleInfoDisplayPatch.Container != null)
            {
                var hudTransform = HudManager.Instance?.transform;
                if (hudTransform != null)
                {
                    RoleInfoDisplayPatch.Container.transform.SetParent(hudTransform, false);
                    RoleInfoDisplayPatch.Container.transform.localPosition = new Vector3(-5.7f, 2.5f, -1f);
                    RoleInfoDisplayPatch.Container.SetActive(true);
                }
            }
        }
        catch
        {
            // ruh roh
        }
    }
}

[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.OnDestroy))]
public static class IntroCutscenePatch
{
    public static void Postfix()
    {
        RoleInfoDisplayPatch._introFinished = true;
    }
}
