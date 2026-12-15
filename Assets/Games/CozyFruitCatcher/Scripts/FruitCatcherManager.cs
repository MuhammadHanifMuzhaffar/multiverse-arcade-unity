using System.Collections.Generic;
using System.Globalization;
using Multiverse.Hub;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Multiverse.Games.CozyFruitCatcher
{
    public sealed class FruitCatcherManager : MonoBehaviour
    {
        private enum RoundState { Ready, Playing, Paused, GameOver }

        private const string GameFolder = "CozyFruitCatcher";
        private const string BestScoreKey = "CozyFruitCatcher.BestScore";
        private const string MusicVolumeKey = "CozyFruitCatcher.MusicVolume";
        private const string SfxVolumeKey = "CozyFruitCatcher.SfxVolume";

        private const float MaxKeyboardSpeed = 9.5f;
        private const float MaxDragSpeed = 18f;
        private const float FruitMargin = 0.70f;
        private const float StarAmplitude = 0.38f;
        private const float OrderDuration = 18f;
        private const int OrderBonusPoints = 50;

        private static readonly float[] SpawnIntervals = { 0.85f, 0.65f, 0.48f, 0.32f };
        private static readonly float[] GravityScales = { 0.75f, 1.05f, 1.40f, 1.85f };
        private static readonly float[] BombChances = { 0.08f, 0.12f, 0.17f, 0.22f };

        [Header("World")]
        [SerializeField] private Camera gameCamera;
        [SerializeField] private SpriteRenderer orchard;
        [SerializeField] private Rigidbody2D basket;
        [SerializeField] private SpriteRenderer basketArt;
        [SerializeField] private Sprite basketNeutral, basketHappy, basketSurprised;
        [SerializeField] private BoxCollider2D mouth, missZone;
        [SerializeField] private FallingItem itemPrefab;
        [SerializeField] private Transform itemPool;
        [SerializeField] private Sprite apple, orange, grapes, starFruit, bomb;
        [SerializeField] private ParticleSystem catchParticles;

        [Header("HUD")]
        [SerializeField] private Text scoreText, bestText, comboText, readyText, popupText;
        [SerializeField] private Image[] hearts = new Image[3];
        [SerializeField] private Sprite heartFull, heartEmpty;
        [SerializeField] private GameObject pausePanel, gameOverPanel;
        [SerializeField] private Text resultScore, resultCombo, resultBest, newRecordText;

        [Header("Audio")]
        [SerializeField] private AudioSource music, catchAudio, eventAudio;
        [SerializeField] private AudioClip catchClip, missClip, bombClip, comboClip;

        [Header("Fitur Tambahan (Pesanan & Audio Slider)")]
        [SerializeField] private Image orderIcon;
        [SerializeField] private Text orderText;
        [SerializeField] private Image orderTimerFill;
        [SerializeField] private Slider musicSlider, sfxSlider;

        private readonly Stack<FallingItem> available = new Stack<FallingItem>();
        private readonly List<FallingItem> active = new List<FallingItem>();
        private RoundState state, beforePause;
        private int lives, score, best, comboStreak, peakCombo;
        private float readyRemaining, elapsed, nextSpawn, nextArrival, previousX;
        private bool hasSpawned, previousBomb, recordBeaten, readyToPlay;

        private bool isDraggingBasket;
        private float axis, dragTargetX, dragOffsetX, basketVelocity, basketTilt, viewAspect;
        private float faceTime, popupTime, shakeTime;
        private Vector3 cameraHome, basketArtScale;
        private Color popupColor;

        private FallingItem.Kind orderKind;
        private int orderProgress, orderTarget;
        private float orderRemaining;

        private float musicBaseVolume, catchBaseVolume, eventBaseVolume;
        private float musicVolume = 1f, sfxVolume = 1f;

        public bool IsGameOver => state == RoundState.GameOver;
        public bool IsPlaying => state == RoundState.Playing;
        internal BoxCollider2D Mouth => mouth;
        internal BoxCollider2D MissZone => missZone;

        private void Start()
        {
            cameraHome = gameCamera.transform.position;
            basketArtScale = basketArt.transform.localScale;
            popupColor = popupText.color;
            viewAspect = -1f;

            musicBaseVolume = music.volume;
            catchBaseVolume = catchAudio.volume;
            eventBaseVolume = eventAudio.volume;
            InitAudioSliders();

            for (int i = 0; i < 24; i++)
                available.Push(CreateItem());

            readyToPlay = true;
            RestartRound();
        }

        private void InitAudioSliders()
        {
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, 1f));
            ApplyAudioVolumes();

            if (musicSlider != null)
            {
                musicSlider.minValue = 0f;
                musicSlider.maxValue = 1f;
                musicSlider.SetValueWithoutNotify(musicVolume);
                musicSlider.onValueChanged.RemoveListener(SetMusicVolume);
                musicSlider.onValueChanged.AddListener(SetMusicVolume);
            }
            if (sfxSlider != null)
            {
                sfxSlider.minValue = 0f;
                sfxSlider.maxValue = 1f;
                sfxSlider.SetValueWithoutNotify(sfxVolume);
                sfxSlider.onValueChanged.RemoveListener(SetSfxVolume);
                sfxSlider.onValueChanged.AddListener(SetSfxVolume);
            }
        }

        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
            ApplyAudioVolumes();
        }

        public void SetSfxVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
            ApplyAudioVolumes();
        }

        private void ApplyAudioVolumes()
        {
            music.volume = musicBaseVolume * musicVolume;
            catchAudio.volume = catchBaseVolume * sfxVolume;
            eventAudio.volume = eventBaseVolume * sfxVolume;
        }

        public void RestartRound()
        {
            if (!readyToPlay) return;
            RestoreGlobals();
            ClearItems();
            catchParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            catchAudio.Stop();
            eventAudio.Stop();
            if (!music.isPlaying) music.Play();

            state = RoundState.Ready;
            lives = 3;
            score = 0;
            comboStreak = 0;
            peakCombo = 0;
            best = PlayerPrefs.GetInt(BestScoreKey, 0);
            int hubBest = Mathf.RoundToInt(MultiverseScores.Load(GameFolder, 0f));
            if (hubBest > best)
            {
                best = hubBest;
                PlayerPrefs.SetInt(BestScoreKey, best);
            }
            else if (best > hubBest)
            {
                SyncHubBestScore();
            }
            recordBeaten = false;
            readyRemaining = 1.35f;
            elapsed = 0f;
            nextSpawn = 0.35f;
            nextArrival = 0f;
            hasSpawned = false;
            previousBomb = false;
            isDraggingBasket = false;
            basketVelocity = 0f;
            basketTilt = 0f;
            axis = 0f;
            faceTime = popupTime = shakeTime = 0f;

            gameCamera.transform.position = cameraHome;
            basketArt.sprite = basketNeutral;
            basketArt.transform.localScale = basketArtScale;
            basketArt.transform.localRotation = Quaternion.identity;

            RefreshView();
            basket.position = new Vector2(cameraHome.x, BasketY());
            pausePanel.SetActive(false);
            gameOverPanel.SetActive(false);
            readyText.gameObject.SetActive(true);
            popupText.gameObject.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

            RollNextOrder(initial: true);
            RefreshHud();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (state == RoundState.Paused) ResumeRound();
                else if (state == RoundState.Ready || state == RoundState.Playing) PauseRound();
                return;
            }

            if (state == RoundState.Paused) return;
            if (state == RoundState.GameOver &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.R)))
            {
                RestartRound();
                return;
            }

            if (!Mathf.Approximately(viewAspect, gameCamera.aspect)) RefreshView();

            float dt = Time.deltaTime;
            UpdateFeedback(dt);
            if (state == RoundState.GameOver) return;
            ReadInput();

            if (state == RoundState.Ready)
            {
                readyRemaining -= dt;
                if (readyRemaining > 0f) return;
                state = RoundState.Playing;
                readyText.gameObject.SetActive(false);
                return;
            }

            elapsed += dt;
            UpdateOrderTimer(dt);
            if (elapsed >= nextSpawn) TrySpawn();
        }

        private void ReadInput()
        {
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            axis = (right ? 1f : 0f) - (left ? 1f : 0f);

            if (left || right)
            {
                isDraggingBasket = false;
                return;
            }

            Vector2 pointer = Input.mousePosition;
            Vector3 world = gameCamera.ScreenToWorldPoint(new Vector3(pointer.x, pointer.y, -cameraHome.z));

            if (Input.GetMouseButtonDown(0))
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (!overUi && gameCamera.pixelRect.Contains(pointer) && IsPointerOnBasket(world))
                {
                    isDraggingBasket = true;
                    dragOffsetX = basket.position.x - world.x;
                }
            }

            if (!Input.GetMouseButton(0))
            {
                isDraggingBasket = false;
            }

            if (isDraggingBasket)
            {
                dragTargetX = world.x + dragOffsetX;
            }
        }

        private bool IsPointerOnBasket(Vector3 worldPoint)
        {
            Vector2 pos = basket.position;
            return Mathf.Abs(worldPoint.x - pos.x) <= 1.75f && Mathf.Abs(worldPoint.y - pos.y) <= 1.15f;
        }

        private void FixedUpdate()
        {
            if (state != RoundState.Ready && state != RoundState.Playing) return;

            float dt = Time.fixedDeltaTime;
            float halfWidth = gameCamera.orthographicSize * viewAspect;
            float halfArt = Mathf.Min(1.60f, halfWidth);
            float lower = cameraHome.x - halfWidth + halfArt;
            float upper = cameraHome.x + halfWidth - halfArt;
            float x = basket.position.x;

            float target = Mathf.Clamp(dragTargetX, lower, upper);
            float requested = isDraggingBasket
                ? Mathf.Clamp((target - x) * 18f, -MaxDragSpeed, MaxDragSpeed)
                : axis * MaxKeyboardSpeed;
            float accel = isDraggingBasket ? 180f : 85f;

            basketVelocity = Mathf.MoveTowards(basketVelocity, requested, accel * dt);
            float nextX = x + basketVelocity * dt;
            if (isDraggingBasket && (target - x) * (target - nextX) <= 0f)
            {
                nextX = target;
                basketVelocity = 0f;
            }
            float clampedX = Mathf.Clamp(nextX, lower, upper);
            if (!Mathf.Approximately(nextX, clampedX)) basketVelocity = 0f;
            basket.MovePosition(new Vector2(clampedX, BasketY()));
        }

        private float BasketY() => cameraHome.y - gameCamera.orthographicSize + 1.55f;

        private void RefreshView()
        {
            viewAspect = gameCamera.aspect;
            float halfHeight = gameCamera.orthographicSize;
            float viewWidth = 2f * halfHeight * viewAspect;
            Vector2 artSize = orchard.sprite.bounds.size;
            float cover = Mathf.Max(viewWidth / artSize.x, 2f * halfHeight / artSize.y);
            orchard.transform.localScale = new Vector3(cover, cover, 1f);
            orchard.transform.position = new Vector3(cameraHome.x, cameraHome.y, 1f);
            missZone.transform.position = new Vector3(cameraHome.x, cameraHome.y - halfHeight - 1.25f, 0f);
            missZone.size = new Vector2(viewWidth + 4f, 0.8f);
        }

        private void TrySpawn()
        {
            int stage = elapsed < 30f ? 0 : elapsed < 60f ? 1 : elapsed < 120f ? 2 : 3;
            FallingItem.Kind kind = RollKind(stage);
            float gravity = GravityScales[stage] * (kind == FallingItem.Kind.Grapes ? 1.22f : 1f);
            float startY = cameraHome.y + gameCamera.orthographicSize + 0.70f;
            float drop = startY - (BasketY() + mouth.offset.y);
            float flight = Mathf.Sqrt(2f * drop / (-Physics2D.gravity.y * gravity));
            float arrival = elapsed + flight;

            if (hasSpawned && arrival < nextArrival + 0.24f)
            {
                nextSpawn = elapsed + (nextArrival + 0.24f - arrival);
                return;
            }

            float halfWidth = gameCamera.orthographicSize * viewAspect;
            float edge = Mathf.Max(0f, halfWidth - Mathf.Max(FruitMargin, 1.60f - mouth.size.x * 0.33f));
            float min = cameraHome.x - edge;
            float max = cameraHome.x + edge;
            float targetX = hasSpawned ? Mathf.Clamp(previousX, min, max) : basket.position.x;
            float travelTime = hasSpawned ? arrival - nextArrival : flight;
            float reach = Mathf.Max(0f, travelTime * 7.5f - 0.40f);
            float low = Mathf.Max(min, targetX - reach);
            float high = Mathf.Min(max, targetX + reach);
            float x = Random.Range(low, high);

            if (previousBomb && kind == FallingItem.Kind.Bomb)
            {
                if (x > previousX - 1.1f && x < previousX + 1.1f)
                {
                    if (high >= previousX + 1.1f) x = Random.Range(previousX + 1.1f, high);
                    else if (low <= previousX - 1.1f) x = Random.Range(low, previousX - 1.1f);
                    else kind = FallingItem.Kind.Apple;
                }
            }

            if (kind == FallingItem.Kind.StarFruit)
            {
                float inset = Mathf.Min(edge, StarAmplitude);
                x = Mathf.Clamp(x, min + inset, max - inset);
            }

            FallingItem item = available.Count == 0 ? CreateItem() : available.Pop();
            active.Add(item);
            item.Launch(this, kind, SpriteFor(kind), new Vector2(x, startY), gravity, StarAmplitude);
            previousX = x;
            previousBomb = kind == FallingItem.Kind.Bomb;
            hasSpawned = true;
            nextArrival = arrival;
            nextSpawn = elapsed + SpawnIntervals[stage];
        }

        private Sprite SpriteFor(FallingItem.Kind kind)
        {
            switch (kind)
            {
                case FallingItem.Kind.Orange: return orange;
                case FallingItem.Kind.Grapes: return grapes;
                case FallingItem.Kind.StarFruit: return starFruit;
                case FallingItem.Kind.Bomb: return bomb;
                default: return apple;
            }
        }

        private FallingItem.Kind RollKind(int stage)
        {
            if (elapsed >= 4f && Random.value < BombChances[stage]) return FallingItem.Kind.Bomb;
            float roll = Random.value;
            if (roll < 0.045f) return FallingItem.Kind.StarFruit;
            if (roll < 0.25f) return FallingItem.Kind.Grapes;
            if (roll < 0.59f) return FallingItem.Kind.Orange;
            return FallingItem.Kind.Apple;
        }

        private FallingItem CreateItem()
        {
            FallingItem item = Instantiate(itemPrefab, itemPool);
            item.gameObject.SetActive(false);
            return item;
        }

        internal void Resolve(FallingItem item, bool caught)
        {
            if (!IsPlaying || !active.Remove(item)) return;
            FallingItem.Kind kind = item.Type;
            Retire(item);

            if (kind == FallingItem.Kind.Bomb)
            {
                if (caught) CatchBomb();
                return;
            }
            if (!caught)
            {
                RegisterMiss();
                return;
            }

            int points;
            switch (kind)
            {
                case FallingItem.Kind.Orange: points = 15; break;
                case FallingItem.Kind.Grapes: points = 20; break;
                case FallingItem.Kind.StarFruit: points = 50; break;
                default: points = 10; break;
            }
            CatchFruitInternal(points, kind);
        }

        public void CatchFruit(int basePoints) => CatchFruitInternal(basePoints, FallingItem.Kind.Apple);

        private void CatchFruitInternal(int basePoints, FallingItem.Kind kind)
        {
            if (!IsPlaying) return;
            comboStreak++;
            peakCombo = Mathf.Max(comboStreak, peakCombo);
            int earned = (basePoints * MultiplierTenths() + 5) / 10;

            bool orderCompleted = false;
            if (kind == orderKind)
            {
                orderProgress++;
                if (orderProgress >= orderTarget)
                {
                    orderCompleted = true;
                    earned += OrderBonusPoints;
                    RollNextOrder(initial: false);
                }
                else
                {
                    RefreshOrderHud();
                }
            }

            score += earned;
            if (score > best)
            {
                best = score;
                recordBeaten = true;
                PlayerPrefs.SetInt(BestScoreKey, best);
            }

            catchAudio.pitch = 1f + Mathf.Min(comboStreak - 1, 12) * 0.035f;
            catchAudio.PlayOneShot(catchClip);
            if (orderCompleted || comboStreak % 5 == 0) eventAudio.PlayOneShot(comboClip);

            basketArt.sprite = basketHappy;
            faceTime = 0.30f;
            catchParticles.transform.position = mouth.bounds.center;
            catchParticles.Emit(orderCompleted ? 15 : 9);

            popupText.text = orderCompleted ? $"+{earned}!" : $"+{earned}";
            popupTime = 0.52f;
            popupText.gameObject.SetActive(true);
            RefreshHud();
        }

        private void RollNextOrder(bool initial)
        {
            FallingItem.Kind[] candidates = { FallingItem.Kind.Apple, FallingItem.Kind.Orange, FallingItem.Kind.Grapes };
            FallingItem.Kind chosen = candidates[Random.Range(0, candidates.Length)];
            if (!initial && chosen == orderKind)
            {
                int nextIndex = (System.Array.IndexOf(candidates, orderKind) + Random.Range(1, candidates.Length)) % candidates.Length;
                chosen = candidates[nextIndex];
            }

            orderKind = chosen;
            orderTarget = elapsed >= 60f ? 4 : 3;
            orderProgress = 0;
            orderRemaining = OrderDuration;
            RefreshOrderHud();
        }

        private void UpdateOrderTimer(float dt)
        {
            if (orderTimerFill == null && orderText == null) return;
            orderRemaining = Mathf.Max(0f, orderRemaining - dt);
            if (orderTimerFill != null) orderTimerFill.fillAmount = orderRemaining / OrderDuration;
            if (orderRemaining > 0f) return;

            comboStreak = 0;
            basketArt.sprite = basketSurprised;
            faceTime = 0.30f;
            eventAudio.PlayOneShot(missClip);
            RollNextOrder(initial: false);
            RefreshHud();
        }

        private void RefreshOrderHud()
        {
            if (orderIcon != null) orderIcon.sprite = SpriteFor(orderKind);
            if (orderText != null) orderText.text = $"Pesanan {orderProgress}/{orderTarget}";
            if (orderTimerFill != null) orderTimerFill.fillAmount = Mathf.Clamp01(orderRemaining / OrderDuration);
        }

        public void RegisterMiss()
        {
            if (!IsPlaying) return;
            comboStreak = 0;
            lives--;
            basketArt.sprite = basketSurprised;
            faceTime = 0.30f;
            eventAudio.PlayOneShot(missClip);
            RefreshHud();
            if (lives <= 0) FinishRound();
        }

        public void CatchBomb()
        {
            if (!IsPlaying) return;
            lives = 0;
            isDraggingBasket = false;
            basketArt.sprite = basketSurprised;
            faceTime = 0.30f;
            shakeTime = 0.23f;
            eventAudio.PlayOneShot(bombClip);
            RefreshHud();
            FinishRound();
        }

        private int MultiplierTenths() => 10 + (comboStreak / 5) * 2;

        private void RefreshHud()
        {
            scoreText.text = $"Skor {score}";
            bestText.text = $"Rekor {best}";
            comboText.text = comboStreak >= 2
                ? $"Kombo {comboStreak}  ×{(MultiplierTenths() / 10f).ToString("F1", CultureInfo.GetCultureInfo("id-ID"))}"
                : "";
            for (int i = 0; i < hearts.Length; i++) hearts[i].sprite = i < lives ? heartFull : heartEmpty;
        }

        private void UpdateFeedback(float dt)
        {
            float targetTilt = (state == RoundState.Ready || state == RoundState.Playing)
                ? Mathf.Clamp(-basketVelocity * 0.85f, -10f, 10f)
                : 0f;
            basketTilt = Mathf.Lerp(basketTilt, targetTilt, 1f - Mathf.Exp(-14f * dt));
            basketArt.transform.localRotation = Quaternion.Euler(0f, 0f, basketTilt);

            if (faceTime > 0f)
            {
                faceTime = Mathf.Max(0f, faceTime - dt);
                float wave = Mathf.Sin(Mathf.PI * faceTime / 0.30f);
                basketArt.transform.localScale = Vector3.Scale(basketArtScale,
                    new Vector3(1f + wave * 0.12f, 1f - wave * 0.10f, 1f));
                if (faceTime <= 0f) basketArt.sprite = basketNeutral;
            }
            if (popupTime > 0f)
            {
                popupTime = Mathf.Max(0f, popupTime - dt);
                float progress = 1f - popupTime / 0.52f;
                Vector3 world = mouth.bounds.center + Vector3.up * (0.45f + progress * 0.65f);
                Vector2 screen = gameCamera.WorldToScreenPoint(world);
                RectTransform parent = (RectTransform)popupText.rectTransform.parent;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out Vector2 local);
                popupText.rectTransform.anchoredPosition = local;
                Color color = popupColor;
                color.a *= Mathf.Min(1f, (1f - progress) * 2.5f);
                popupText.color = color;
                if (popupTime <= 0f) popupText.gameObject.SetActive(false);
            }
            if (shakeTime > 0f)
            {
                shakeTime = Mathf.Max(0f, shakeTime - dt);
                float displacement = Mathf.Sin(shakeTime * 120f) * (shakeTime / 0.23f) * 0.14f;
                gameCamera.transform.position = cameraHome + Vector3.right * displacement;
            }
        }

        private void PauseRound()
        {
            beforePause = state;
            state = RoundState.Paused;
            isDraggingBasket = false;
            basketVelocity = 0f;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            pausePanel.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        public void ResumeRound()
        {
            if (state != RoundState.Paused) return;
            RestoreGlobals();
            state = beforePause;
            isDraggingBasket = false;
            pausePanel.SetActive(false);
            PlayerPrefs.Save();
        }

        private void FinishRound()
        {
            state = RoundState.GameOver;
            isDraggingBasket = false;
            basketVelocity = 0f;
            ClearItems();
            SyncHubBestScore();
            PlayerPrefs.Save();
            resultScore.text = $"Skor {score}";
            resultCombo.text = $"Kombo tertinggi {peakCombo}";
            resultBest.text = $"Rekor {best}";
            newRecordText.gameObject.SetActive(recordBeaten);
            gameOverPanel.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void ClearItems()
        {
            for (int i = active.Count - 1; i >= 0; i--) Retire(active[i]);
            active.Clear();
        }

        private void Retire(FallingItem item)
        {
            item.gameObject.SetActive(false);
            available.Push(item);
        }

        public void PrepareForHub()
        {
            RestoreGlobals();
            music.Stop();
            catchAudio.Stop();
            eventAudio.Stop();
            SyncHubBestScore();
            PlayerPrefs.Save();
        }

        private void SyncHubBestScore()
        {
            if (best <= 0) return;
            MultiverseScores.Submit(GameFolder, best);
        }

        private static void RestoreGlobals()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDisable()
        {
            if (!readyToPlay) return;
            RestoreGlobals();
            SyncHubBestScore();
            PlayerPrefs.Save();
        }
    }
}
