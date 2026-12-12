using Hazel;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

[BepInPlugin("modforge.modmetavibora", "Metavíbora", "0.1.0")]
public class ModMetaviboraPlugin : BasePlugin {
  public override void Load() => new Harmony("modforge.modmetavibora").PatchAll();
}

[HarmonyPatch(typeof(VersionShower), nameof(VersionShower.Start))]
static class VersaoPatch {
  static void Postfix(VersionShower __instance) => __instance.text.text += "\n" + "Metavíbora ";
}


static class Acido {
  internal const byte Rpc = 210;
  internal static readonly System.Collections.Generic.Dictionary<byte, byte> Pedidos = new();
  internal static readonly System.Collections.Generic.Dictionary<byte, float> Corpos = new();
}

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
static class AcidoHudPatch {
  static KillButton botao;
  static HudManager hud;
  static void Postfix(HudManager __instance) {
    Dissolver();
    var eu = PlayerControl.LocalPlayer;
    var matar = __instance.KillButton;
    if (eu == null || matar == null) return;
    hud = __instance;
    if (botao == null) {
      botao = Object.Instantiate(matar, matar.transform.parent);
      var clique = botao.GetComponent<PassiveButton>();
      clique.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
      clique.OnClick.AddListener((System.Action)Usar);
    }
    bool mostrar = matar.gameObject.activeSelf && eu.Data?.Role?.Role == AmongUs.GameOptions.RoleTypes.Shapeshifter;
    botao.gameObject.SetActive(mostrar);
    if (!mostrar) return;
    botao.buttonLabelText.text = "ÁCIDO";
    var max = GameOptionsManager.Instance.CurrentGameOptions.GetFloat(AmongUs.GameOptions.FloatOptionNames.KillCooldown);
    botao.SetCoolDown(eu.killTimer, max);
    if (matar.currentTarget != null && eu.killTimer <= 0f) botao.SetEnabled(); else botao.SetDisabled();
    botao.graphic.color = new Color(0.55f, 1f, 0.3f, botao.graphic.color.a);
  }

  static void Usar() {
    var eu = PlayerControl.LocalPlayer;
    if (eu == null || hud == null || !eu.CanMove || eu.killTimer > 0f) return;
    var alvo = hud.KillButton.currentTarget;
    if (alvo == null) return;
    Acido.Pedidos[alvo.PlayerId] = eu.PlayerId;
    var w = AmongUsClient.Instance.StartRpcImmediately(eu.NetId, Acido.Rpc, SendOption.Reliable, -1);
    w.Write(alvo.PlayerId);
    AmongUsClient.Instance.FinishRpcImmediately(w);
    eu.CmdCheckMurder(alvo);
  }

  static void Dissolver() {
    if (MeetingHud.Instance != null || ShipStatus.Instance == null) { Acido.Corpos.Clear(); Acido.Pedidos.Clear(); return; }
    if (Acido.Corpos.Count == 0) return;
    foreach (var body in Object.FindObjectsOfType<DeadBody>()) {
      if (Acido.Corpos.TryGetValue(body.ParentId, out var fim) && Time.time >= fim) {
        Acido.Corpos.Remove(body.ParentId);
        Object.Destroy(body.gameObject);
      }
    }
  }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
static class AcidoRpcPatch {
  static void Postfix(PlayerControl __instance, byte callId, MessageReader reader) {
    if (callId == Acido.Rpc) Acido.Pedidos[reader.ReadByte()] = __instance.PlayerId;
  }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer))]
static class AcidoMortePatch {
  static void Postfix(PlayerControl __instance, PlayerControl target, MurderResultFlags resultFlags) {
    if (target == null || !Acido.Pedidos.TryGetValue(target.PlayerId, out var autor)) return;
    Acido.Pedidos.Remove(target.PlayerId);
    if (autor == __instance.PlayerId && (resultFlags & MurderResultFlags.Succeeded) != 0)
      Acido.Corpos[target.PlayerId] = Time.time + 10f;
  }
}
