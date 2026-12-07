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
        config = session.Config;

        int winner = Mathf.Clamp(session.winner, 0, RoboSession.PlayerCount - 1);
        RoboData data = session.GetRobotOf(winner);
        bool secondary = session.useSecondaryColor[winner];

        winnerText.text = "JOGADOR " + (winner + 1) + " VENCEU!";
        robotText.text = "Robô: " + data.displayName + " (cor " + data.GetColorName(secondary) + ")";
        scoreText.text = "Rounds: Jogador 1  " + session.roundWins[0] + " x " + session.roundWins[1] + "  Jogador 2";
        hintText.text = "Aperte CONFIRMAR (Espaço / Enter / A) para voltar à seleção de robôs";

        preview = Instantiate(config.previewPrefab, previewPosition, Quaternion.Euler(0f, 180f, 0f));
        preview.transform.localScale = Vector3.one * data.size * 1.4f;
        RoboVisuals.Tint(preview, data.GetColor(secondary));
        RoboVisuals.SetIdlePose(preview);

        for (int i = 0; i < RoboSession.PlayerCount; i++)
        {
            inputs[i] = RoboInputRouter.CreateForPlayer(config.inputActions, i);
            RoboInputRouter.EnableMap(inputs[i], RoboInputRouter.SelectionMap);
            confirm[i] = inputs[i].FindActionMap(RoboInputRouter.SelectionMap, true).FindAction("Confirmar", true);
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
        if (leaving || config == null)
        {
            return;
        }

        if (preview != null)
        {
            preview.transform.Rotate(0f, previewSpinSpeed * Time.deltaTime, 0f, Space.World);
        }

        timer += Time.deltaTime;

        bool pressed = false;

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

            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadScene(config.selectionScene);
            }
            else
            {
                SceneManager.LoadScene(config.selectionScene);
            }
        }
    }
}
