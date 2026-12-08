using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance;

    [Header("Lộ trình Màn chơi")]
    public LevelData[] allLevels; 
    public int currentLevelIndex = 0; 
    
    [Header("Tài nguyên")]
    public GameObject tilePrefab; 
    public Sprite[] tileSprites; 
    public SpriteRenderer backgroundRenderer; 

    [Header("Giao diện Home, Phá đảo & Chuyển cảnh")]
    public GameObject homePanel;     
    public GameObject toBeContinuedPanel; // Bảng hiện khi phá đảo hết các màn
    public Image screenFadeImage;    
    public float transitionDuration = 1f;

    void Awake()
    {
        if (Instance == null) Instance = this;
    }

    void Start()
    {
        if (screenFadeImage != null)
        {
            Color c = screenFadeImage.color;
            c.a = 0f;
            screenFadeImage.color = c;
            screenFadeImage.raycastTarget = false;
        }

        if (toBeContinuedPanel != null)
        {
            toBeContinuedPanel.SetActive(false);
        }

        if (homePanel != null)
        {
            homePanel.SetActive(true);
        }
        else
        {
            GenerateLevel();
        }
    }

    public void StartGameFromHome()
    {
        currentLevelIndex = 0; 

        if (screenFadeImage != null)
        {
            screenFadeImage.DOKill();
            screenFadeImage.raycastTarget = true;

            if (GameManager.Instance != null) GameManager.Instance.FadeBgmVolume(0f, transitionDuration);

            screenFadeImage.DOFade(1f, transitionDuration).OnComplete(() => {
                if (homePanel != null) homePanel.SetActive(false);
                if (toBeContinuedPanel != null) toBeContinuedPanel.SetActive(false);
                GenerateLevel();
                
                if (GameManager.Instance != null) GameManager.Instance.FadeBgmVolume(1f, transitionDuration);
                screenFadeImage.DOFade(0f, transitionDuration).OnComplete(() => {
                    screenFadeImage.raycastTarget = false;
                });
            });
        }
        else
        {
            if (homePanel != null) homePanel.SetActive(false);
            if (toBeContinuedPanel != null) toBeContinuedPanel.SetActive(false);
            GenerateLevel();
        }
    }

    public void BackToHome()
    {
        DOTween.KillAll();

        if (screenFadeImage != null)
        {
            screenFadeImage.raycastTarget = true;
            if (GameManager.Instance != null) GameManager.Instance.FadeBgmVolume(0f, transitionDuration);

            screenFadeImage.DOFade(1f, transitionDuration).OnComplete(() => {
                Tile[] oldTiles = FindObjectsByType<Tile>(FindObjectsSortMode.None);
                foreach (Tile t in oldTiles) Destroy(t.gameObject);

                if (toBeContinuedPanel != null) toBeContinuedPanel.SetActive(false);
                if (homePanel != null) homePanel.SetActive(true);
                
                if (GameManager.Instance != null) GameManager.Instance.FadeBgmVolume(1f, transitionDuration);
                screenFadeImage.DOFade(0f, transitionDuration).OnComplete(() => {
                    screenFadeImage.raycastTarget = false;
                });
            });
        }
        else
        {
            Tile[] oldTiles = FindObjectsByType<Tile>(FindObjectsSortMode.None);
            foreach (Tile t in oldTiles) Destroy(t.gameObject);

            if (toBeContinuedPanel != null) toBeContinuedPanel.SetActive(false);
            if (homePanel != null) homePanel.SetActive(true);
        }
    }

    public void GenerateLevel()
    {
        if (currentLevelIndex >= allLevels.Length)
        {
            ShowToBeContinuedScreen();
            return;
        }

        LevelData currentData = allLevels[currentLevelIndex];
        
        if (backgroundRenderer != null && currentData.backgroundImage != null)
        {
            backgroundRenderer.sprite = currentData.backgroundImage;
        }

        int totalTiles = currentData.tilePositions.Count;
        float maxAnimTime = 0f;

        for (int i = 0; i < totalTiles; i++)
        {
            Vector3 targetPos = currentData.tilePositions[i];
            Vector3 spawnPos = targetPos + new Vector3(0, 10f, 0); 

            GameObject newTile = Instantiate(tilePrefab, spawnPos, Quaternion.identity);
            Tile tileScript = newTile.GetComponent<Tile>();
            
            tileScript.layerIndex = currentData.tileLayers[i];
            tileScript.type = currentData.tileTypes[i]; 
            tileScript.originalPos = targetPos; 
            newTile.GetComponent<SpriteRenderer>().sprite = tileSprites[(int)currentData.tileTypes[i]];

            newTile.GetComponent<BoxCollider2D>().enabled = false;

            float delay = i * 0.02f; 
            float duration = 0.4f;   

            newTile.transform.DOMove(targetPos, duration)
                .SetDelay(delay)
                .SetEase(Ease.OutBack)
                .OnComplete(() => {
                    if (newTile != null)
                    {
                        newTile.GetComponent<BoxCollider2D>().enabled = true; 
                    }
                });

            if (delay + duration > maxAnimTime)
            {
                maxAnimTime = delay + duration;
            }
        }

        Invoke(nameof(CallGameManagerStart), maxAnimTime + 0.05f);
    }

    void CallGameManagerStart()
    {
        GameManager.Instance.StartNewLevel(allLevels[currentLevelIndex].timeLimit);
    }

    void ShowToBeContinuedScreen()
    {
        if (toBeContinuedPanel != null)
        {
            toBeContinuedPanel.transform.DOKill();
            toBeContinuedPanel.transform.localScale = Vector3.zero;
            toBeContinuedPanel.SetActive(true);
            toBeContinuedPanel.transform.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack);
        }
    }

    public void LoadNextLevel()
    {
        currentLevelIndex++;

        if (screenFadeImage != null)
        {
            screenFadeImage.DOKill();
            screenFadeImage.raycastTarget = true;
            if (GameManager.Instance != null) GameManager.Instance.FadeBgmVolume(0f, transitionDuration);

            screenFadeImage.DOFade(1f, transitionDuration).OnComplete(() => {
                if (currentLevelIndex >= allLevels.Length)
                {
                    ShowToBeContinuedScreen();
                }
                else
                {
                    GenerateLevel();
                }

                if (GameManager.Instance != null) GameManager.Instance.FadeBgmVolume(1f, transitionDuration);
                screenFadeImage.DOFade(0f, transitionDuration).OnComplete(() => {
                    screenFadeImage.raycastTarget = false;
                });
            });
        }
        else
        {
            if (currentLevelIndex >= allLevels.Length)
            {
                ShowToBeContinuedScreen();
            }
            else
            {
                GenerateLevel();
            }
        }
    }

    public void RestartCurrentLevel()
    {
        DOTween.KillAll();

        if (screenFadeImage != null)
        {
            screenFadeImage.raycastTarget = true;
            if (GameManager.Instance != null) GameManager.Instance.FadeBgmVolume(0f, transitionDuration);

            screenFadeImage.DOFade(1f, transitionDuration).OnComplete(() => {
                Tile[] oldTiles = FindObjectsByType<Tile>(FindObjectsSortMode.None);
                foreach (Tile t in oldTiles)
                {
                    Destroy(t.gameObject);
                }
                GenerateLevel();

                if (GameManager.Instance != null) GameManager.Instance.FadeBgmVolume(1f, transitionDuration);
                screenFadeImage.DOFade(0f, transitionDuration).OnComplete(() => {
                    screenFadeImage.raycastTarget = false;
                });
            });
        }
        else
        {
            Tile[] oldTiles = FindObjectsByType<Tile>(FindObjectsSortMode.None);
            foreach (Tile t in oldTiles)
            {
                Destroy(t.gameObject);
            }
            GenerateLevel();
        }
    }
}