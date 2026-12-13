using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cria uma cópia do Input Action asset para cada jogador, ligada aos dispositivos dele.
/// - Jogador 1: teclado (WASD + Espaço) e, se existir, o gamepad 1.
/// - Jogador 2: teclado (setas + Ctrl direito/Enter) e, se existir, o gamepad 2 (ou o 1, se só houver um).
/// Os Action Maps ("Selecao" e "Jogo") ficam no asset RoboInput.inputactions.
/// </summary>
public static class RoboInputRouter
{
    public const string SelectionMap = "Selecao";
    public const string GameplayMap = "Jogo";

    public static InputActionAsset CreateForPlayer(InputActionAsset source, int playerIndex)
    {
        // Cópia independente do asset para este jogador (InputActionAsset é um ScriptableObject).
        InputActionAsset copy = Object.Instantiate(source);

        // A máscara por grupo ("P1"/"P2") escolhe só os bindings desse jogador.
        copy.bindingMask = InputBinding.MaskByGroup(playerIndex == 0 ? "P1" : "P2");

        var devices = new System.Collections.Generic.List<InputDevice>();

        if (Keyboard.current != null)
        {
            devices.Add(Keyboard.current);
        }

        Gamepad pad = GetGamepadFor(playerIndex);

        if (pad != null)
        {
            devices.Add(pad);
        }

        copy.devices = devices.ToArray();

        return copy;
    }

    private static Gamepad GetGamepadFor(int playerIndex)
    {
        var pads = Gamepad.all;

        if (pads.Count == 0)
        {
            return null;
        }

        if (pads.Count == 1)
        {
            // Só um controle: fica com o jogador 1 (o jogador 2 usa o teclado).
            return playerIndex == 0 ? pads[0] : null;
        }

        return pads[Mathf.Min(playerIndex, pads.Count - 1)];
    }

    public static void EnableMap(InputActionAsset asset, string mapName)
    {
        asset.Disable();
        InputActionMap map = asset.FindActionMap(mapName, true);
        map.Enable();
    }
}
