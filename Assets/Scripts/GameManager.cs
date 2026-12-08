using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; // Thêm thư viện UI để điều khiển Slider và Toggle
using System.Linq;
using DG.Tweening;
using TMPro;
using FMODUnity;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Slot Tray Configuration")]
    public Transform[] traySlots; 
    private int maxCapacity = 7;

    [Header("Game Juice (Hiệu ứng)")]
    public GameObject matchEffectPrefab; 

    [Header("Âm thanh FMOD")]
    public EventReference clickSound; 
    public EventReference matchSound; 
    public EventReference bgmEvent; 
    public EventReference winSound;
    public EventReference gameOverSound;
    private FMOD.Studio.EventInstance bgmInstance; 
    private FMOD.Studio.Bus masterBus; // Bus điều khiển âm lượng tổng của FMOD
    
    [Header("Thời gian & Giao diện")]
    public TextMeshProUGUI timerText; 
    public GameObject gameOverPanel;  
    public GameObject winPanel; 

    [Header("Cài đặt (Setting UI)")]
    public GameObject settingPanel;
    public Slider masterVolumeSlider;
    public Toggle bgmToggle;
    public Toggle sfxToggle;

    private bool isBgmOn = true;
    private bool isSfxOn = true;

    [Header("Hệ thống Combo Match")]
    public float comboResetWindow = 3f;
    private int matchComboCount = 0;
    private float lastMatchTime = -10f;
    
    private float currentTime;
    private bool isTimerRunning = false;
    public bool isGameOver = false; 
    private bool isShuffling = false; 

    private Color initialTimerColor = Color.white;
    private int lastTickSecond = -1;
    private bool isTimerPanic = false;

    private List<Tile> tilesInTray = new List<Tile>();
    private int totalTilesInLevel = 0;
    private Stack<Tile> moveHistory = new Stack<Tile>();

    void Awake()
    {
        if (Instance == null) Instance = this;
        
        if (timerText != null)
        {
            initialTimerColor = timerText.color;
        }
    }

    void Start()
    {
        // Lấy Master Bus của FMOD để chỉnh âm lượng tổng
        masterBus = RuntimeManager.GetBus("bus:/");

        // Nạp lại cài đặt âm thanh đã lưu từ lần chơi trước
        LoadAudioSettings();

        // Khởi tạo nhạc nền và chỉ phát nếu người chơi đang bật BGM
        if (!bgmEvent.IsNull)
        {
            bgmInstance = RuntimeManager.CreateInstance(bgmEvent);
            if (isBgmOn) bgmInstance.start();
        }
    }

    // --- HỆ THỐNG SETTING ÂM THANH ---

    void LoadAudioSettings()
    {
        float savedVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        isBgmOn = PlayerPrefs.GetInt("BgmOn", 1) == 1;
        isSfxOn = PlayerPrefs.GetInt("SfxOn", 1) == 1;

        if (masterBus.isValid()) masterBus.setVolume(savedVolume);

        // Đồng bộ trạng thái lên giao diện Slider & Toggle (không kích hoạt sự kiện ngược)
        if (masterVolumeSlider != null) masterVolumeSlider.SetValueWithoutNotify(savedVolume);
        if (bgmToggle != null) bgmToggle.SetIsOnWithoutNotify(isBgmOn);
        if (sfxToggle != null) sfxToggle.SetIsOnWithoutNotify(isSfxOn);
    }

    public void OpenSettingPanel()
    {
        if (settingPanel != null)
        {
            settingPanel.transform.DOKill();
            settingPanel.transform.localScale = Vector3.zero;
            settingPanel.SetActive(true);
            settingPanel.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    public void CloseSettingPanel()
    {
        if (settingPanel != null)
        {
            settingPanel.transform.DOKill();
            settingPanel.transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack).SetUpdate(true)
                .OnComplete(() => settingPanel.SetActive(false));
        }
    }

    // Gắn vào sự kiện On Value Changed (Single) của Slider_MasterVolume
    public void OnMasterVolumeChanged(float value)
    {
        if (masterBus.isValid()) masterBus.setVolume(value);
        PlayerPrefs.SetFloat("MasterVolume", value);
        PlayerPrefs.Save();
    }

    // Gắn vào sự kiện On Value Changed (Boolean) của Toggle_BGM
    public void OnBgmToggleChanged(bool isOn)
    {
        isBgmOn = isOn;
        PlayerPrefs.SetInt("BgmOn", isOn ? 1 : 0);
        PlayerPrefs.Save();

        if (bgmInstance.isValid())
        {
            if (isBgmOn)
            {
                bgmInstance.getPlaybackState(out FMOD.Studio.PLAYBACK_STATE state);
                if (state != FMOD.Studio.PLAYBACK_STATE.PLAYING)
                {
                    bgmInstance.start();
                }
                bgmInstance.setPaused(false);
            }
            else
            {
                bgmInstance.setPaused(true);
            }
        }
    }

    // Gắn vào sự kiện On Value Changed (Boolean) của Toggle_SFX
    public void OnSfxToggleChanged(bool isOn)
    {
        isSfxOn = isOn;
        PlayerPrefs.SetInt("SfxOn", isOn ? 1 : 0);
        PlayerPrefs.Save();

        // Phát thử tiếng Click khi người chơi vừa bật lại SFX để phản hồi
        if (isSfxOn && !clickSound.IsNull)
        {
            RuntimeManager.PlayOneShot(clickSound);
        }
    }

    public void PlayButtonClickSound()
    {
        if (isSfxOn && !clickSound.IsNull)
        {
            RuntimeManager.PlayOneShot(clickSound);
        }
    }

    public void PlayMatchComboSound()
    {
        if (!isSfxOn || matchSound.IsNull) return;

        if (Time.time - lastMatchTime <= comboResetWindow)
        {
            matchComboCount = Mathf.Min(matchComboCount + 1, 8);
        }
        else
        {
            matchComboCount = 0;
        }
        lastMatchTime = Time.time;

        float targetPitch = 1.0f + (matchComboCount * 0.5f);
        FMOD.Studio.EventInstance matchInstance = RuntimeManager.CreateInstance(matchSound);
        matchInstance.setPitch(targetPitch);
        matchInstance.start();
        matchInstance.release();
    }

    private Tween bgmFadeTween;

    // Hàm giảm nhỏ hoặc tăng dần âm lượng nhạc nền BGM (targetVolume từ 0f đến 1f)
    public void FadeBgmVolume(float targetVolume, float duration)
    {
        if (!bgmInstance.isValid()) return;

        bgmFadeTween?.Kill();
        bgmInstance.getVolume(out float currentVol);

        bgmFadeTween = DOVirtual.Float(currentVol, targetVolume, duration, (val) => {
            if (bgmInstance.isValid())
            {
                bgmInstance.setVolume(val);
            }
        }).SetUpdate(true);
    }

    // ---------------------------------

    void Update()
    {
        // Tạm dừng đếm ngược thời gian khi người chơi đang mở bảng Setting
        if (settingPanel != null && settingPanel.activeSelf) return;

        if (isTimerRunning && !isGameOver)
        {
            currentTime -= Time.deltaTime; 
            UpdateTimerUI();

            if (currentTime <= 10f && currentTime > 0f && timerText != null)
            {
                if (!isTimerPanic)
                {
                    isTimerPanic = true;
                    timerText.DOColor(Color.red, 0.3f);
                }

                int currentSec = Mathf.CeilToInt(currentTime);
                if (currentSec != lastTickSecond)
                {
                    lastTickSecond = currentSec;
                    timerText.transform.DOKill();
                    timerText.transform.localScale = Vector3.one;
                    timerText.transform.DOPunchScale(new Vector3(0.25f, 0.25f, 0f), 0.35f, 5, 0.5f);
                }
            }

            if (currentTime <= 0)
            {
                currentTime = 0;
                UpdateTimerUI();
                TriggerGameOver("HẾT GIỜ!");
            }
        }
    }

    void UpdateTimerUI()
    {
        if (timerText != null)
        {
            int minutes = Mathf.FloorToInt(currentTime / 60);
            int seconds = Mathf.FloorToInt(currentTime % 60);
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds); 
        }
    }

    public void StartNewLevel(float timeLimit)
    {
        tilesInTray.Clear();
        moveHistory.Clear();
        
        isGameOver = false;
        isShuffling = false;
        currentTime = timeLimit;
        isTimerRunning = true;
        matchComboCount = 0;

        isTimerPanic = false;
        lastTickSecond = -1;
        if (timerText != null)
        {
            timerText.DOKill();
            timerText.transform.DOKill();
            timerText.color = initialTimerColor;
            timerText.transform.localScale = Vector3.one;
        }
        
        if (gameOverPanel != null) gameOverPanel.SetActive(false); 
        if (winPanel != null) winPanel.SetActive(false); 

        totalTilesInLevel = FindObjectsByType<Tile>(FindObjectsSortMode.None).Length;
        RefreshAllTilesState();

        // Khôi phục nhạc nền về 1.0f khi bắt đầu màn mới
        FadeBgmVolume(1f, 0.3f);
    }

    public void AddTileToTray(Tile clickedTile)
    {
        // Chặn bấm gạch khi đang mở bảng Setting
        if (settingPanel != null && settingPanel.activeSelf) return;
        if (isGameOver || isShuffling || tilesInTray.Count >= maxCapacity) return;

        // Chỉ phát tiếng Click nếu đang bật SFX
        if (isSfxOn && !clickSound.IsNull) RuntimeManager.PlayOneShot(clickSound);

        clickedTile.GetComponent<BoxCollider2D>().enabled = false;
        tilesInTray.Add(clickedTile);
        moveHistory.Push(clickedTile); 

        tilesInTray = tilesInTray.OrderBy(t => t.type).ToList();
        
        UpdateTrayVisuals();
        CheckForMatch();
        RefreshAllTilesState(); 
    }

    void UpdateTrayVisuals()
    {
        bool isDanger = (tilesInTray.Count == maxCapacity - 1);

        for (int i = 0; i < tilesInTray.Count; i++)
        {
            Tile currentTile = tilesInTray[i];

            currentTile.transform.DOKill();
            currentTile.transform.rotation = Quaternion.identity;

            currentTile.transform.DOMove(traySlots[i].position, 0.25f).SetEase(Ease.OutBack);
            currentTile.transform.DOScale(Vector3.one * 0.85f, 0.25f);
            currentTile.GetComponent<SpriteRenderer>().sortingOrder = 100; 

            if (isDanger)
            {
                currentTile.transform.DOShakeRotation(0.4f, new Vector3(0, 0, 12f), 15, 90f, false)
                    .SetLoops(-1, LoopType.Restart);
            }
        }
    }

    void CheckForMatch()
    {
        var matchGroup = tilesInTray.GroupBy(t => t.type).FirstOrDefault(g => g.Count() >= 3);

        if (matchGroup != null)
        {
            List<Tile> matchedTiles = matchGroup.Take(3).ToList();
            
            int centerIndex = tilesInTray.IndexOf(matchedTiles[1]);
            Vector3 centerPos = traySlots[centerIndex].position;

            foreach (Tile t in matchedTiles)
            {
                tilesInTray.Remove(t);
                totalTilesInLevel--;
            }

            moveHistory.Clear();

            Sequence mergeSeq = DOTween.Sequence();
            mergeSeq.AppendInterval(0.22f);

            mergeSeq.AppendCallback(() => {
                foreach (Tile t in matchedTiles)
                {
                    t.transform.DOKill();
                    t.transform.rotation = Quaternion.identity;
                }
                matchedTiles[1].GetComponent<SpriteRenderer>().sortingOrder = 105;
            });

            mergeSeq.Append(matchedTiles[0].transform.DOMove(centerPos, 0.15f).SetEase(Ease.InBack));
            mergeSeq.Join(matchedTiles[2].transform.DOMove(centerPos, 0.15f).SetEase(Ease.InBack));
            mergeSeq.Join(matchedTiles[1].transform.DOPunchScale(new Vector3(0.2f, 0.2f, 0), 0.15f, 1));

            mergeSeq.AppendCallback(() => {
                if (matchEffectPrefab != null) 
                    Instantiate(matchEffectPrefab, centerPos, Quaternion.identity);
                
                // Phát tiếng Match tăng cao độ theo Combo
                PlayMatchComboSound();

                foreach (Tile t in matchedTiles)
                {
                    if (t != null)
                    {
                        t.transform.DOScale(Vector3.zero, 0.15f).OnComplete(() => Destroy(t.gameObject));
                    }
                }

                UpdateTrayVisuals();
            });

            if (totalTilesInLevel <= 0)
            {
                isTimerRunning = false; 
                Invoke(nameof(ShowWinUI), 1.0f); 
            }
        }
        else
        {
            if (tilesInTray.Count >= maxCapacity)
            {
                TriggerGameOver("KHAY ĐÃ ĐẦY!"); 
            }
        }
    }

    void ShowWinUI()
    {
        isGameOver = true; 

        // Giảm nhỏ BGM xuống 0.2f để làm nổi bật tiếng Win
        FadeBgmVolume(0.2f, 0.3f);

        if (isSfxOn && !winSound.IsNull)
        {
            RuntimeManager.PlayOneShot(winSound);
        }

        if (winPanel != null)
        {
            winPanel.transform.DOKill();
            winPanel.transform.localScale = Vector3.zero;
            winPanel.SetActive(true);
            winPanel.transform.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack);
        }
    }

    public void NextLevelFromUI()
    {
        if (winPanel != null) winPanel.SetActive(false);
        LevelManager.Instance.LoadNextLevel(); 
    }

    void TriggerGameOver(string reason)
    {
        isGameOver = true;
        isTimerRunning = false;

        // Giảm nhỏ BGM xuống 0.2f để làm nổi bật tiếng Game Over
        FadeBgmVolume(0.2f, 0.3f);

        if (isSfxOn && !gameOverSound.IsNull)
        {
            RuntimeManager.PlayOneShot(gameOverSound);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.transform.DOKill();
            gameOverPanel.transform.localScale = Vector3.zero;
            gameOverPanel.SetActive(true);
            gameOverPanel.transform.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack);
        }
    }

    public void RetryLevel()
    {
        LevelManager.Instance.RestartCurrentLevel();
    }

    public void RefreshAllTilesState()
    {
        Tile[] allTilesOnBoard = FindObjectsByType<Tile>(FindObjectsSortMode.None);
        foreach (Tile t in allTilesOnBoard)
        {
            if (!tilesInTray.Contains(t)) t.CheckIfBlocked();
        }
    }

    // --- CÁC KỸ NĂNG BOOSTER ---

    public void UseUndoBooster()
    {
        if (isGameOver || isShuffling || moveHistory.Count == 0) return; 
        Tile lastTile = moveHistory.Pop();
        if (tilesInTray.Contains(lastTile))
        {
            tilesInTray.Remove(lastTile);

            lastTile.transform.DOKill();
            lastTile.transform.rotation = Quaternion.identity;
            lastTile.transform.DOScale(Vector3.one, 0.3f);

            lastTile.transform.DOMove(lastTile.originalPos, 0.3f).SetEase(Ease.InOutQuad); 
            lastTile.GetComponent<BoxCollider2D>().enabled = true; 
            lastTile.GetComponent<SpriteRenderer>().sortingOrder = lastTile.layerIndex; 
            UpdateTrayVisuals();
            RefreshAllTilesState();
        }
    }

    public void UseReturnBooster()
    {
        if (isGameOver || isShuffling || tilesInTray.Count == 0) return;
        int count = Mathf.Min(3, tilesInTray.Count);
        for (int i = 0; i < count; i++)
        {
            Tile t = tilesInTray[tilesInTray.Count - 1]; 
            tilesInTray.RemoveAt(tilesInTray.Count - 1);

            t.transform.DOKill();
            t.transform.rotation = Quaternion.identity;
            t.transform.DOScale(Vector3.one, 0.3f);

            t.transform.DOMove(t.originalPos, 0.3f).SetEase(Ease.InOutQuad);
            t.GetComponent<BoxCollider2D>().enabled = true;
            t.GetComponent<SpriteRenderer>().sortingOrder = t.layerIndex;
        }
        moveHistory.Clear(); 
        UpdateTrayVisuals();
        RefreshAllTilesState();
    }

    public void UseHintBooster()
    {
        if (isGameOver || isShuffling) return;
        var availableTiles = FindObjectsByType<Tile>(FindObjectsSortMode.None).Where(t => !t.isBlocked && !tilesInTray.Contains(t)).ToList();
        var match = availableTiles.GroupBy(t => t.type).FirstOrDefault(g => g.Count() >= 3);
        if (match != null)
        {
            foreach (Tile t in match.Take(3))
            {
                t.transform.DOPunchScale(new Vector3(0.2f, 0.2f, 0), 0.5f, 5);
                t.GetComponent<SpriteRenderer>().color = Color.yellow; 
            }
        }
    }

    public void UseShuffleBooster()
    {
        if (isGameOver || isShuffling) return;
        
        var boardTiles = FindObjectsByType<Tile>(FindObjectsSortMode.None)
            .Where(t => !tilesInTray.Contains(t))
            .ToList();

        if (boardTiles.Count <= 1) return;

        isShuffling = true;
        Vector3 centerPoint = Vector3.zero;

        Sequence shuffleSeq = DOTween.Sequence();

        foreach (Tile t in boardTiles)
        {
            t.transform.DOKill();
            t.GetComponent<BoxCollider2D>().enabled = false;
            t.GetComponent<SpriteRenderer>().sortingOrder = 50 + t.layerIndex;

            shuffleSeq.Join(t.transform.DOMove(centerPoint, 0.25f).SetEase(Ease.InBack));
            shuffleSeq.Join(t.transform.DORotate(new Vector3(0, 0, 360f), 0.25f, RotateMode.FastBeyond360));
        }

        shuffleSeq.AppendCallback(() => {
            for (int i = 0; i < boardTiles.Count; i++)
            {
                int randomIndex = Random.Range(i, boardTiles.Count);
                TileType tempType = boardTiles[i].type;
                boardTiles[i].type = boardTiles[randomIndex].type;
                boardTiles[randomIndex].type = tempType;

                SpriteRenderer sr1 = boardTiles[i].GetComponent<SpriteRenderer>();
                SpriteRenderer sr2 = boardTiles[randomIndex].GetComponent<SpriteRenderer>();
                Sprite tempSprite = sr1.sprite;
                sr1.sprite = sr2.sprite;
                sr2.sprite = tempSprite;
            }
        });

        foreach (Tile t in boardTiles)
        {
            shuffleSeq.Join(t.transform.DOMove(t.originalPos, 0.3f).SetEase(Ease.OutBack));
            shuffleSeq.Join(t.transform.DORotate(Vector3.zero, 0.3f));
        }

        shuffleSeq.OnComplete(() => {
            foreach (Tile t in boardTiles)
            {
                if (t != null)
                {
                    t.GetComponent<SpriteRenderer>().sortingOrder = t.layerIndex;
                    t.GetComponent<BoxCollider2D>().enabled = true;
                }
            }
            RefreshAllTilesState();
            isShuffling = false;
        });
    }

    void OnDestroy()
    {
        if (bgmInstance.isValid())
        {
            bgmInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            bgmInstance.release();
        }
    }
}