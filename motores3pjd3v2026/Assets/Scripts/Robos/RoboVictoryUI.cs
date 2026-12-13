using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Tela de vitória: mostra o jogador vencedor (1 ou 2), o robô que ele controlava e depois
/// volta para a seleção de robôs (ao apertar o botão de confirmar ou após alguns segundos).
/// </summary>
public class RoboVictoryUI : MonoBehaviour
{
    [SerializeField] private RoboGameConfig gameConfig;
    [SerializeField] private GameObject previewObject;
    [SerializeField] private TMP_Text winnerText;
    [SerializeField] private TMP_Text robotText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private Vector3 previewPosition = new Vector3(0f, 0.6f, 0f);
    [SerializeField] private float previewSpinSpeed = 45f;
    [SerializeField] private float autoReturnSeconds = 12f;

    private RoboSession session;
    private RoboGameConfig config;
    private GameObject preview;
    private readonly InputActionAsset[] inputs = new InputActionAsset[RoboSession.PlayerCount];
    private readonly InputAction[] confirm = new InputAction[RoboSession.PlayerCount];
    private float timer;
    private bool leaving;

    private void Start()
    {
        session = RoboSession.Instance;
        session.SetConfig(gameConfig);
        config = session.Config;

        try
        {
            int winner = Mathf.Clamp(session.winner, 0, RoboSession.PlayerCount - 1);
            RoboData data = session.GetRobotOf(winner);
            bool secondary = session.useSecondaryColor[winner];

            winnerText.text = "JOGADOR " + (winner + 1) + " VENCEU!";
            robotText.text = data != null ? "Robô: " + data.displayName + " (cor " + data.GetColorName(secondary) + ")" : string.Empty;
            scoreText.text = "Rounds: Jogador 1  " + session.roundWins[0] + " x " + session.roundWins[1] + "  Jogador 2";
            hintText.text = "Aperte CONFIRMAR (Espaço / Enter / A) para voltar à seleção de robôs";

            preview = previewObject;

            if (preview == null && config != null && config.previewPrefab != null)
            {
                preview = Instantiate(config.previewPrefab, previewPosition, Quaternion.Euler(0f, 180f, 0f));
            }

            if (preview != null && data != null)
            {
                preview.transform.localScale = Vector3.one * data.size * 1.4f;
                RoboVisuals.Tint(preview, data.GetColor(secondary));
                RoboVisuals.SetIdlePose(preview);
            }

            if (config != null && config.inputActions != null)
            {
                for (int i = 0; i < RoboSession.PlayerCount; i++)
                {
                    inputs[i] = RoboInputRouter.CreateForPlayer(config.inputActions, i);
                    RoboInputRouter.EnableMap(inputs[i], RoboInputRouter.SelectionMap);
                    confirm[i] = inputs[i].FindActionMap(RoboInputRouter.SelectionMap, true).FindAction("Confirmar", true);
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex);
        }
    }

    private void OnDestroy()
    {
        for (int i = 0; i < inputs.Length; i++)
        {
            if (inputs[i] != null)
            {
                inputs[i].Disable();
                Destroy(inputs[i]);
            }
        }
    }

    private void Update()
    {
        if (leaving)
        {
            return;
        }

        if (preview != null)
        {
            preview.transform.Rotate(0f, previewSpinSpeed * Time.deltaTime, 0f, Space.World);
        }

        timer += Time.deltaTime;

        Keyboard kb = Keyboard.current;
        bool pressed = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);

        for (int i = 0; i < confirm.Length; i++)
        {
            if (confirm[i] != null && confirm[i].WasPressedThisFrame())
            {
                pressed = true;
            }
        }

        if (pressed || timer >= autoReturnSeconds)
        {
            leaving = true;
            session.ResetMatch();

            string selection = config != null ? config.selectionScene : "SelecaoRobos";

            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadScene(selection);
            }
            else
            {
                SceneManager.LoadScene(selection);
            }
        }
    }
}
