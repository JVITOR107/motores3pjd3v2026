using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Singleton da cena de Gameplay. Cria os jogadores (PlayerInput), liga cada um a um
/// dispositivo/esquema de controle e divide a tela, com uma câmera por jogador.
///
/// Dispositivos (nesta ordem): cada gamepad conectado vira um jogador; quem sobrar usa o teclado,
/// compartilhado: Teclado 1 (WASD) e Teclado 2 (setas).
/// </summary>
public class LocalMultiplayerManager : MonoBehaviour
{
    public static LocalMultiplayerManager Instance { get; private set; }

    private const string SchemeKeyboardP1 = "Keyboard_P1";
    private const string SchemeKeyboardP2 = "Keyboard_P2";
    private const string SchemeGamepad = "Gamepad";

    [Header("Jogadores")]
    [SerializeField] private GameObject playerPrefab;
    [SerializeField, Range(1, 2)] private int playerCount = 2;
    [SerializeField] private Vector3[] spawnPositions;
    [SerializeField] private float spawnYaw = 90f;
    [SerializeField] private Color[] playerColors;

    [Header("Tela dividida")]
    [Tooltip("Ligado: um jogador em cada lado (esquerda/direita). Desligado: um em cima e outro embaixo.")]
    [SerializeField] private bool sideBySide = true;

    private readonly List<PlayerInput> players = new List<PlayerInput>();

    public IReadOnlyList<PlayerInput> Players => players;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        SpawnPlayers();
        KeepSingleAudioListener();
    }

    private void SpawnPlayers()
    {
        var gamepads = Gamepad.all;
        int keyboardPlayers = 0;

        for (int i = 0; i < playerCount; i++)
        {
            string scheme;
            InputDevice device;

            if (i < gamepads.Count)
            {
                scheme = SchemeGamepad;
                device = gamepads[i];
            }
            else
            {
                scheme = keyboardPlayers == 0 ? SchemeKeyboardP1 : SchemeKeyboardP2;
                device = Keyboard.current;
                keyboardPlayers++;
            }

            SpawnPlayer(i, scheme, device);
        }
    }

    private void SpawnPlayer(int index, string scheme, InputDevice device)
    {
        if (device == null)
        {
            Debug.LogWarning("[LocalMultiplayerManager] Nenhum dispositivo para o Jogador " + (index + 1));
        }

        // O PlayerInput do prefab usa o Input Action asset MultiplayerInput; aqui só escolhemos o esquema.
        PlayerInput playerInput = PlayerInput.Instantiate(playerPrefab, index, scheme, index, device);
        players.Add(playerInput);

        Transform root = playerInput.transform.root;
        root.name = "Player" + (index + 1);

        // Posiciona (o CharacterController precisa ficar desligado enquanto se teleporta).
        CharacterController controller = playerInput.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;

        Vector3 position = spawnPositions != null && spawnPositions.Length > 0
            ? spawnPositions[index % spawnPositions.Length]
            : Vector3.zero;
        root.SetPositionAndRotation(position, Quaternion.Euler(0f, spawnYaw, 0f));

        if (controller != null) controller.enabled = true;

        SetupCamera(playerInput, root, index);
        ApplyColor(root, index);

        Debug.Log("[LocalMultiplayerManager] Jogador " + (index + 1) + " -> esquema " + scheme);
    }

    private void SetupCamera(PlayerInput playerInput, Transform root, int index)
    {
        Camera cam = root.GetComponentInChildren<Camera>(true);
        if (cam == null) return;

        // Cada jogador ocupa metade da tela.
        if (playerCount <= 1)
        {
            cam.rect = new Rect(0f, 0f, 1f, 1f);
        }
        else if (sideBySide)
        {
            cam.rect = new Rect(index * 0.5f, 0f, 0.5f, 1f);
        }
        else
        {
            cam.rect = new Rect(0f, index == 0 ? 0.5f : 0f, 1f, 0.5f);
        }

        playerInput.camera = cam;

        // Cada jogador usa um canal do Cinemachine (Channel01, Channel02...), assim uma câmera
        // virtual só é exibida pelo Brain do seu próprio jogador.
        OutputChannels channel = (OutputChannels)(1 << (index + 1));

        CinemachineBrain brain = cam.GetComponent<CinemachineBrain>();
        if (brain != null) brain.ChannelMask = channel;

        CinemachineCamera virtualCamera = root.GetComponentInChildren<CinemachineCamera>(true);
        if (virtualCamera != null) virtualCamera.OutputChannel = channel;
    }

    private void ApplyColor(Transform root, int index)
    {
        if (playerColors == null || playerColors.Length == 0) return;

        Color color = playerColors[index % playerColors.Length];
        var block = new MaterialPropertyBlock();

        foreach (Renderer rendererComponent in root.GetComponentsInChildren<Renderer>())
        {
            if (rendererComponent is ParticleSystemRenderer) continue;

            rendererComponent.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            rendererComponent.SetPropertyBlock(block);
        }
    }

    // Só pode existir um AudioListener ativo na cena.
    private void KeepSingleAudioListener()
    {
        bool kept = false;

        foreach (PlayerInput player in players)
        {
            foreach (AudioListener listener in player.transform.root.GetComponentsInChildren<AudioListener>(true))
            {
                listener.enabled = !kept;
                kept = true;
            }
        }
    }
}
