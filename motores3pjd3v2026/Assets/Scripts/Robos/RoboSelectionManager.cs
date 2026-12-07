using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tela de seleção de robôs. Cada jogador navega (esquerda/direita) entre os assets RoboData,
/// confirma, e quando os dois confirmam a partida começa.
/// Se os dois escolherem o mesmo robô, o jogador 2 recebe automaticamente a cor secundária.
/// Usa o Action Map "Selecao" do Input Action asset.
/// </summary>
public class RoboSelectionManager : MonoBehaviour
{
    [System.Serializable]
    public class PanelRefs
    {
        public TMP_Text nameText;
        public TMP_Text descriptionText;
        public TMP_Text statsText;
        public TMP_Text colorText;
        public TMP_Text statusText;
        public Image swatch;
    }

    [SerializeField] private PanelRefs[] panels = new PanelRefs[RoboSession.PlayerCount];
    [SerializeField] private TMP_Text bannerText;
    [SerializeField] private Vector3[] previewPositions = { new Vector3(-3f, 0.65f, 0f), new Vector3(3f, 0.65f, 0f) };
    [SerializeField] private float previewSpinSpeed = 35f;

    private RoboGameConfig config;
    private RoboSession session;

    private readonly InputActionAsset[] inputs = new InputActionAsset[RoboSession.PlayerCount];
    private readonly InputAction[] navigate = new InputAction[RoboSession.PlayerCount];
    private readonly InputAction[] confirm = new InputAction[RoboSession.PlayerCount];
    private readonly InputAction[] cancel = new InputAction[RoboSession.PlayerCount];

    private readonly GameObject[] previews = new GameObject[RoboSession.PlayerCount];
    private readonly int[] lastDirection = new int[RoboSession.PlayerCount];
    private readonly bool[] confirmed = new bool[RoboSession.PlayerCount];
    private bool starting;

    private void Start()
    {
        session = RoboSession.Instance;
        config = session.Config;

        if (config == null || config.robots == null || config.robots.Length == 0)
        {
            Debug.LogError("[RoboSelectionManager] Nenhum RoboData configurado em RoboGameConfig (Assets/Resources).");
            enabled = false;
            return;
        }

        session.ResetMatch();

        // 1) Primeiro cria os robôs de exibição (assim eles aparecem mesmo se algo der errado no input).
        for (int i = 0; i < RoboSession.PlayerCount; i++)
        {
            session.selectedRobot[i] = Mathf.Clamp(session.selectedRobot[i], 0, config.robots.Length - 1);
            previews[i] = CreatePreview(i);
        }

        // 2) Depois liga os controles (Action Map "Selecao").
        for (int i = 0; i < RoboSession.PlayerCount; i++)
        {
            try
            {
                inputs[i] = RoboInputRouter.CreateForPlayer(config.inputActions, i);
                RoboInputRouter.EnableMap(inputs[i], RoboInputRouter.SelectionMap);

                InputActionMap map = inputs[i].FindActionMap(RoboInputRouter.SelectionMap, true);
                navigate[i] = map.FindAction("Navegar", true);
                confirm[i] = map.FindAction("Confirmar", true);
                cancel[i] = map.FindAction("Voltar", true);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[RoboSelectionManager] Erro ao configurar o input do jogador " + (i + 1) + ": " + ex);
            }
        }

        if (bannerText != null)
        {
            bannerText.text = string.Empty;
        }

        RefreshAll();
    }

    private GameObject CreatePreview(int player)
    {
        GameObject preview = null;

        if (config.previewPrefab != null)
        {
            preview = Instantiate(config.previewPrefab, previewPositions[player], Quaternion.Euler(0f, 180f, 0f));
        }

        // Plano B: se o prefab não tiver nada visível, usa uma cápsula (para nunca ficar vazio).
        if (preview == null || preview.GetComponentsInChildren<Renderer>().Length == 0)
        {
            Debug.LogWarning("[RoboSelectionManager] RoboPreview sem modelo visível; usando uma cápsula no lugar.");

            if (preview != null)
            {
                Destroy(preview);
            }

            preview = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            preview.transform.SetPositionAndRotation(previewPositions[player] + Vector3.up, Quaternion.identity);
        }

        preview.name = "Preview_Jogador" + (player + 1);
        RoboVisuals.SetIdlePose(preview);
        Debug.Log("[RoboSelectionManager] Robô de exibição do jogador " + (player + 1) + " criado em " + preview.transform.position);

        return preview;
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
        if (starting)
        {
            return;
        }

        for (int i = 0; i < RoboSession.PlayerCount; i++)
        {
            if (previews[i] != null)
            {
                previews[i].transform.Rotate(0f, previewSpinSpeed * Time.deltaTime, 0f, Space.World);
            }

            if (navigate[i] == null)
            {
                continue;
            }

            float x = navigate[i].ReadValue<Vector2>().x;
            int direction = x > 0.6f ? 1 : (x < -0.6f ? -1 : 0);

            if (!confirmed[i] && direction != 0 && direction != lastDirection[i])
            {
                ChangeRobot(i, direction);
            }

            if (Mathf.Abs(x) < 0.3f)
            {
                lastDirection[i] = 0;
            }
            else if (direction != 0)
            {
                lastDirection[i] = direction;
            }

            if (confirm[i].WasPressedThisFrame() && !confirmed[i])
            {
                confirmed[i] = true;
                RefreshAll();
            }
            else if (cancel[i].WasPressedThisFrame() && confirmed[i])
            {
                confirmed[i] = false;
                RefreshAll();
            }
        }

        if (confirmed[0] && confirmed[1])
        {
            StartCoroutine(StartMatch());
        }
    }

    private void ChangeRobot(int player, int direction)
    {
        int count = config.robots.Length;
        session.selectedRobot[player] = (session.selectedRobot[player] + direction + count) % count;
        RefreshAll();
    }

    private void RefreshAll()
    {
        // Regra da cor: se os dois escolheram o mesmo robô, o jogador 2 fica com a cor secundária.
        bool same = session.selectedRobot[0] == session.selectedRobot[1];
        session.useSecondaryColor[0] = false;
        session.useSecondaryColor[1] = same;

        for (int i = 0; i < RoboSession.PlayerCount; i++)
        {
            RefreshPanel(i);
        }
    }

    private void RefreshPanel(int player)
    {
        RoboData data = session.GetRobotOf(player);
        bool secondary = session.useSecondaryColor[player];
        Color color = data.GetColor(secondary);
        PanelRefs panel = panels[player];

        panel.nameText.text = "<  " + data.displayName + "  >";
        panel.descriptionText.text = data.description;
        panel.statsText.text =
            "Tamanho: " + data.size.ToString("0.00") + "\n" +
            "Velocidade: " + data.moveSpeed.ToString("0.0") + "\n" +
            "Força do empurrão: " + data.pushForce.ToString("0.00") + "\n" +
            "Resistência: " + data.resistance.ToString("0.00") + "\n" +
            "Recarga: " + data.cooldown.ToString("0.0") + " s\n" +
            "Alcance: " + data.pushRange.ToString("0.0") + " m";
        panel.colorText.text = "Cor " + (secondary ? "secundária" : "primária") + ": " + data.GetColorName(secondary);
        panel.swatch.color = color;
        panel.statusText.text = confirmed[player] ? "PRONTO!" : "Escolhendo...";

        if (previews[player] != null)
        {
            previews[player].transform.localScale = Vector3.one * data.size;
            RoboVisuals.Tint(previews[player], color);
        }
    }

    private IEnumerator StartMatch()
    {
        starting = true;

        if (bannerText != null)
        {
            bannerText.text = "Começando a partida...";
        }

        yield return new WaitForSeconds(1f);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadScene(config.arenaScene);
        }
        else
        {
            SceneManager.LoadScene(config.arenaScene);
        }
    }
}
