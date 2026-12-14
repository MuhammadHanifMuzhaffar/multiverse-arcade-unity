using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Multiverse.Games.CozyFruitCatcher
{
    public sealed class FruitCatcherManager : MonoBehaviour
    {
        private enum RoundState { Ready, Playing, Paused, GameOver }
        private const string BestScoreKey = "CozyFruitCatcher.BestScore";
        private const float MaxBasketSpeed = 9f;
        private const float FruitMargin = 0.70f;
        private const float StarAmplitude = 0.30f;
        private static readonly float[] SpawnIntervals = { 1f, 0.8f, 0.6f, 0.4f };
        private static readonly float[] GravityScales = { 0.6f, 0.9f, 1.2f, 1.6f };
        private static readonly float[] BombChances = { 0.05f, 0.08f, 0.11f, 0.15f };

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

        private readonly Stack<FallingItem> available = new Stack<FallingItem>();
        private readonly List<FallingItem> active = new List<FallingItem>();
        private RoundState state, beforePause;
        private int lives, score, best, comboStreak, peakCombo;
        private float readyRemaining, elapsed, nextSpawn, nextArrival, previousX;
        private bool hasSpawned, previousBomb, recordBeaten, readyToPlay;
        private bool mouseMode;
        private float axis, mouseTarget, basketVelocity, viewAspect;
        private float faceTime, popupTime, shakeTime;
        private Vector2 lastMouse;
        private Vector3 cameraHome, basketArtScale;
        private Color popupColor;

        public bool IsGameOver => state == RoundState.GameOver;
        internal BoxCollider2D Mouth => mouth;
        internal BoxCollider2D MissZone => missZone;
        internal bool IsPlaying => state == RoundState.Playing;

        private void Start()
        {
            cameraHome = gameCamera.transform.position;
            basketArtScale = basketArt.transform.localScale;
            popupColor = popupText.color;
            viewAspect = -1f;
            for (int i = 0; i < 24; i++)
                available.Push(CreateItem());

            readyToPlay = true;
            RestartRound();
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
            recordBeaten = false;
            readyRemaining = 1.35f;
            elapsed = 0f;
            nextSpawn = 0.35f;
            nextArrival = 0f;
            hasSpawned = false;
            previousBomb = false;
            mouseMode = false;
            basketVelocity = 0f;
            axis = 0f;
            lastMouse = Input.mousePosition;
            faceTime = popupTime = shakeTime = 0f;
            gameCamera.transform.position = cameraHome;
            basketArt.sprite = basketNeutral;
            basketArt.transform.localScale = basketArtScale;
            RefreshView();
            basket.position = new Vector2(cameraHome.x, BasketY());
            pausePanel.SetActive(false);
            gameOverPanel.SetActive(false);
            readyText.gameObject.SetActive(true);
            popupText.gameObject.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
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
            if (elapsed >= nextSpawn) TrySpawn();
        }

        private void ReadInput()
        {
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            axis = (right ? 1f : 0f) - (left ? 1f : 0f);
            Vector2 pointer = Input.mousePosition;
            if (left || right) mouseMode = false;
            else if ((pointer - lastMouse).sqrMagnitude > 4f &&
                gameCamera.pixelRect.Contains(pointer))
                mouseMode = true;
            if (mouseMode)
            {
                mouseTarget = gameCamera.ScreenToWorldPoint(
                    new Vector3(pointer.x, pointer.y, -cameraHome.z)).x;
            }
            lastMouse = pointer;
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
            float target = Mathf.Clamp(mouseTarget, lower, upper);
            float requested = mouseMode ? Mathf.Clamp((target - x) * 12f, -MaxBasketSpeed, MaxBasketSpeed)
                : axis * MaxBasketSpeed;
            basketVelocity = Mathf.MoveTowards(basketVelocity, requested, 85f * dt);
            float nextX = x + basketVelocity * dt;
            if (mouseMode && (target - x) * (target - nextX) <= 0f)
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
            float gravity = GravityScales[stage] * (kind == FallingItem.Kind.Grapes ? 1.17f : 1f);
            float startY = cameraHome.y + gameCamera.orthographicSize + 0.70f;
            float drop = startY - (BasketY() + mouth.offset.y);
            float flight = Mathf.Sqrt(2f * drop / (-Physics2D.gravity.y * gravity));
            float arrival = elapsed + flight;

            // Keep the expected catch order and allow time for the basket to change sides.
            if (hasSpawned && arrival < nextArrival + 0.35f)
            {
                nextSpawn = elapsed + (nextArrival + 0.35f - arrival);
                return;
            }

            float halfWidth = gameCamera.orthographicSize * viewAspect;
            float edge = Mathf.Max(0f, halfWidth - Mathf.Max(FruitMargin, 1.60f - mouth.size.x * 0.33f));
            float min = cameraHome.x - edge;
            float max = cameraHome.x + edge;
            float targetX = hasSpawned ? Mathf.Clamp(previousX, min, max) : basket.position.x;
            float travelTime = hasSpawned ? arrival - nextArrival : flight;
            float reach = Mathf.Max(0f, travelTime * 6.5f - 0.50f);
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
            Sprite sprite = apple;
            switch (kind)
            {
                case FallingItem.Kind.Orange: sprite = orange; break;
                case FallingItem.Kind.Grapes: sprite = grapes; break;
                case FallingItem.Kind.StarFruit: sprite = starFruit; break;
                case FallingItem.Kind.Bomb: sprite = bomb; break;
            }
            active.Add(item);
            item.Launch(this, kind, sprite, new Vector2(x, startY), gravity, StarAmplitude);
            previousX = x;
            previousBomb = kind == FallingItem.Kind.Bomb;
            hasSpawned = true;
            nextArrival = arrival;
            nextSpawn = elapsed + SpawnIntervals[stage];
        }

        private FallingItem.Kind RollKind(int stage)
        {
            // Give a new player eight seconds to learn both controls safely.
            if (elapsed >= 8f && Random.value < BombChances[stage]) return FallingItem.Kind.Bomb;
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
            CatchFruit(points);
        }

        public void CatchFruit(int basePoints)
        {
            if (!IsPlaying) return;
            comboStreak++;
            peakCombo = Mathf.Max(comboStreak, peakCombo);
            int earned = (basePoints * MultiplierTenths() + 5) / 10;
            score += earned;

            if (score > best)
            {
                best = score;
                recordBeaten = true;
                PlayerPrefs.SetInt(BestScoreKey, best);
            }

            catchAudio.pitch = 1f + Mathf.Min(comboStreak - 1, 12) * 0.035f;
            catchAudio.PlayOneShot(catchClip);
            if (comboStreak % 5 == 0) eventAudio.PlayOneShot(comboClip);
            basketArt.sprite = basketHappy;
            faceTime = 0.30f;
            Vector3 position = mouth.bounds.center;
            catchParticles.transform.position = position;
            catchParticles.Emit(9);
            popupText.text = $"+{earned}";
            popupTime = 0.52f;
            popupText.gameObject.SetActive(true);
            RefreshHud();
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
            lastMouse = Input.mousePosition;
            pausePanel.SetActive(false);
        }

        private void FinishRound()
        {
            state = RoundState.GameOver;
            ClearItems();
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
            PlayerPrefs.Save();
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
            PlayerPrefs.Save();
        }
    }
}

