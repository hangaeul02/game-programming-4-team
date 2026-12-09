using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 진행. House 아래 집 하나가 노트 하나이고, 음악 시간으로 판정한다.
// 썰매와 UI가 같은 프레임의 음악 시간을 읽도록 먼저 실행한다.
[DefaultExecutionOrder(-50)]
public class RhythmGame : MonoBehaviour
{
    public enum Judgement { Perfect, Great, Good, Bad, Miss }

    private enum State { Ready, Playing, Finished }

    [Header("스테이지")]
    // 마지막 스테이지는 클리어하면 전체 합계를 보여 준다.
    [SerializeField, Min(1)] private int stageNumber = 1;
    [SerializeField] private bool isFinalStage;

    [Header("음악")]
    // 클립이 없으면 무음으로 진행
    [SerializeField] private AudioSource music;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip wrongSound;
    [SerializeField] private AudioClip bonusSound;
    [SerializeField] private AudioSource effectsSource;
    [SerializeField] private AudioClip santaLaugh;
    private double nextSantaLaughTime;
    [SerializeField, Min(0f)] private float leadInTime = 2f;
    // 첫 집에 해당하는 곡 시간(초)
    [SerializeField, Min(0f)] private float firstNoteTime = 1f;
    // 양수면 입력을 늦게 친 것으로 본다.
    [SerializeField] private float judgeOffset = 0f;
    // 클립의 이 지점을 곡 시간 0으로 쓴다. (긴 전주 건너뛰기)
    [SerializeField, Min(0f)] private float musicStartTime = 0f;
    // 0이면 곡 끝까지, 0보다 크면 이 곡 시간에서 끝낸다.
    [SerializeField, Min(0f)] private float stageLength = 0f;
    [SerializeField, Min(0f)] private float musicFadeTime = 1.5f;

    [Header("썰매 경로")]
    // 바꾸면 집 배치와 박자가 어긋난다.
    [SerializeField, Min(0.1f)] private float sleighSpeed = 20f;

    [Header("노트(집)")]
    [SerializeField] private Transform houseRoot;
    // 썰매와 집의 좌우(Z) 거리 허용치
    [SerializeField, Min(0.1f)] private float aimTolerance = 5f;
    [SerializeField, Min(0f)] private float endDelay = 2f;

    [Header("판정 범위 (초)")]
    [SerializeField, Min(0.01f)] private float perfectWindow = 0.06f;
    [SerializeField, Min(0.01f)] private float greatWindow = 0.11f;
    [SerializeField, Min(0.01f)] private float goodWindow = 0.16f;
    [SerializeField, Min(0.01f)] private float badWindow = 0.22f;

    [Header("점수와 HP")]
    // Perfect, Great, Good, Bad, Miss 순서
    [SerializeField] private int[] judgementScores = { 300, 200, 100, 50, 0 };
    [SerializeField, Min(1)] private int maxHp = 100;
    [SerializeField, Min(0)] private int missDamage = 5;
    [SerializeField, Min(0)] private int badDamage = 4;
    [SerializeField, Min(0)] private int hitHeal = 1;

    [Header("플레이 UI")]
    [SerializeField] private GameObject playUI;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private Slider hpSlider;
    // Perfect, Great, Good, Bad, Miss 순서
    [SerializeField] private GameObject[] judgementImages = new GameObject[5];
    [SerializeField, Min(0.05f)] private float judgementShowTime = 0.4f;

    [Header("결과")]
    [SerializeField] private EndingUI endingUI;
    [SerializeField] private GameObject clearImage;
    [SerializeField] private GameObject overImage;

    [Header("연출")]
    // 씬에 꺼 둔 원본을 복제해서 쓴다.
    [SerializeField] private ChimneyArrivalEffect hitEffectTemplate;
    [SerializeField] private GameObject arrivalBurstPrefab;
    // 지붕 꼭대기에서 굴뚝 목표까지 높이
    [SerializeField] private float roofOffset = 0.5f;
    // 썰매에 가리지 않게 굴뚝보다 위에서 터뜨린다.
    [SerializeField, Min(0f)] private float burstHeight = 3f;
    [SerializeField, Range(0f, 0.5f)] private float housePunch = 0.12f;

    private class Note
    {
        public Transform house;
        public Vector3 target;
        public double time;
        public bool judged;
    }

    private readonly List<Note> notes = new List<Note>();
    private readonly int[] counts = new int[5];

    private State state = State.Ready;
    private double songStartDsp;
    private double songTime;
    private float startX;
    private int nextIndex;
    private int score;
    private int combo;
    private int hp;
    private Coroutine judgementRoutine;
    private readonly HashSet<Transform> punching = new HashSet<Transform>();

    // 클리어한 스테이지 기록. 씬이 바뀌어도 남고, 새 게임을 시작할 때 비운다.
    private static readonly Dictionary<int, (int score, int[] counts)> clearedStages =
        new Dictionary<int, (int score, int[] counts)>();

    public static void ResetProgress() => clearedStages.Clear();

    // 판정 링 연출용
    public event System.Action<Vector3, Judgement> NoteJudged;

    // 선물 도착 시점을 박자에 맞출 때 쓴다.
    public double LastHitNoteTime { get; private set; }

    public bool IsPlaying => state == State.Playing;
    public float AimTolerance => aimTolerance;
    public float PerfectWindow => perfectWindow;
    public int NoteCount => notes.Count;
    public int NextIndex => nextIndex;
    public double SongTime => songTime;

    // 음악 시간 기준 썰매 X 위치
    public float SleighX => (float)(startX + sleighSpeed * songTime);

    private void Awake()
    {
        // 재생은 StartSong에서 dspTime으로 예약한다.
        if (music != null)
        {
            music.playOnAwake = false;
            music.Stop();
        }
    }

    private void Start()
    {
        BuildNotes();

        hp = maxHp;
        if (hpSlider != null)
        {
            hpSlider.minValue = 0f;
            hpSlider.maxValue = maxHp;
        }

        foreach (GameObject image in judgementImages)
        {
            if (image != null) image.SetActive(false);
        }

        UpdateUI();
        StartSong();
    }

    // 집 X 위치를 시간으로 바꿔 노트 목록을 만든다.
    private void BuildNotes()
    {
        notes.Clear();
        if (houseRoot == null)
        {
            Debug.LogWarning("House Root가 비어 있습니다.", this);
            return;
        }

        float firstX = float.MaxValue;
        foreach (Transform house in houseRoot)
        {
            if (house.gameObject.activeInHierarchy)
                firstX = Mathf.Min(firstX, house.position.x);
        }
        if (firstX == float.MaxValue) return;

        // 첫 집이 firstNoteTime에 오도록 출발 위치를 정한다.
        startX = firstX - sleighSpeed * firstNoteTime;

        foreach (Transform house in houseRoot)
        {
            if (!house.gameObject.activeInHierarchy) continue;
            notes.Add(new Note
            {
                house = house,
                target = RoofPoint(house),
                time = (house.position.x - startX) / sleighSpeed
            });
        }
        notes.Sort((a, b) => a.time.CompareTo(b.time));
    }

    // 집 모델 맨 위를 굴뚝 목표로 쓴다.
    private Vector3 RoofPoint(Transform house)
    {
        float top = house.position.y;
        foreach (Renderer r in house.GetComponentsInChildren<Renderer>())
            top = Mathf.Max(top, r.bounds.max.y);
        return new Vector3(house.position.x, top + roofOffset, house.position.z);
    }

    public double GetNoteTime(int index) => notes[index].time;
    public Vector3 GetNoteTarget(int index) => notes[index].target;
    public bool IsNoteJudged(int index) => notes[index].judged;

    public bool TryGetUpcomingTarget(out Vector3 target)
    {
        for (int i = nextIndex; i < notes.Count; i++)
        {
            if (notes[i].judged) continue;
            target = notes[i].target;
            return true;
        }
        target = Vector3.zero;
        return false;
    }

    private void StartSong()
    {
        if (music == null || music.clip == null)
            Debug.LogWarning("음악 클립이 없어 무음으로 진행합니다.", this);

        songStartDsp = AudioSettings.dspTime + leadInTime;
        if (music != null && music.clip != null)
        {
            music.time = Mathf.Clamp(musicStartTime, 0f, Mathf.Max(0f, music.clip.length - 0.1f));
            music.PlayScheduled(songStartDsp);
        }

        songTime = -leadInTime;
        state = State.Playing;
        nextSantaLaughTime = Random.Range(10f, 25f);
        
    }

    private void Update()
    {
        if (state != State.Playing) return;

        UpdateSongTime();
        CheckMissedNotes();

        if (state != State.Playing) return;

if (songTime > EndTime())
{
    Finish(true);
    return;
}

if (santaLaugh != null && effectsSource != null &&
    songTime >= nextSantaLaughTime)
{
    effectsSource.PlayOneShot(santaLaugh, 0.7f);
    nextSantaLaughTime = songTime + santaLaugh.length + Random.Range(20f, 40f);
}
    }

    // 마지막 노트 + endDelay와 곡(또는 stageLength) 끝 중 늦은 쪽
    private double EndTime()
    {
        double end = notes.Count > 0 ? notes[notes.Count - 1].time + endDelay : endDelay;
        if (stageLength > 0f) end = System.Math.Max(end, stageLength);
        else if (music != null && music.clip != null) end = System.Math.Max(end, music.clip.length - musicStartTime);
        return end;
    }

    // dspTime은 버퍼 단위로 갱신되므로 프레임 시간으로 진행하면서 조금씩 보정한다.
    private void UpdateSongTime()
    {
        songTime += Time.unscaledDeltaTime;
        double audioTime = AudioSettings.dspTime - songStartDsp;
        double diff = audioTime - songTime;

        if (System.Math.Abs(diff) > 0.1) songTime = audioTime;
        else songTime += diff * 0.1;
    }

    // 지나친 집은 Miss
    private void CheckMissedNotes()
    {
        double now = songTime + judgeOffset;
        while (nextIndex < notes.Count)
        {
            Note note = notes[nextIndex];
            if (note.judged)
            {
                nextIndex++;
                continue;
            }
            if (now - note.time <= badWindow) break;

            note.judged = true;
            nextIndex++;
            NoteJudged?.Invoke(note.target, Judgement.Miss);
            Apply(Judgement.Miss);
            if (state != State.Playing) return;
        }
    }

    // Drop 입력 판정. 범위 안에 집이 있으면 true
    public bool TryHit(Vector3 sleighPosition, out Judgement result, out Transform house, out Vector3 target)
    {
        result = Judgement.Miss;
        house = null;
        target = Vector3.zero;
        if (state != State.Playing) return false;

        double now = songTime + judgeOffset;
        Note note = null;
        double bestGap = badWindow;

        for (int i = nextIndex; i < notes.Count; i++)
        {
            Note candidate = notes[i];
            if (candidate.time - now > badWindow) break;
            if (candidate.judged) continue;

            double gap = System.Math.Abs(candidate.time - now);
            if (gap <= bestGap)
            {
                bestGap = gap;
                note = candidate;
            }
        }

        if (note == null) return false;
        note.judged = true;
        LastHitNoteTime = note.time;
        house = note.house;
        target = note.target;

        float aim = Mathf.Abs(note.house.position.z - sleighPosition.z);
        if (aim > aimTolerance) result = Judgement.Miss;
        else if (bestGap <= perfectWindow) result = Judgement.Perfect;
        else if (bestGap <= greatWindow) result = Judgement.Great;
        else if (bestGap <= goodWindow) result = Judgement.Good;
        else result = Judgement.Bad;

        NoteJudged?.Invoke(note.target, result);
        Apply(result);
        return true;
    }

    // 선물이 굴뚝에 도착했을 때
    public void PlayArrival(Transform house, Vector3 target, Judgement result)
    {
        if (house == null) return;
        if (result != Judgement.Bad && result != Judgement.Miss)
        {
            PlayHitEffect(target);
            if (music != null && hitSound != null) music.PlayOneShot(hitSound, 0.85f);
            if (arrivalBurstPrefab != null)
                Destroy(Instantiate(arrivalBurstPrefab, target + Vector3.up * burstHeight, Quaternion.identity), 2f);
        }
        if (housePunch > 0f) StartCoroutine(Punch(house, housePunch, 0.25f));
    }

    private void Apply(Judgement result)
    {
        int index = (int)result;
        counts[index]++;

        if (index < judgementScores.Length)
            score += judgementScores[index];

        if (result == Judgement.Miss || result == Judgement.Bad)
        {
            combo = 0;
            hp -= result == Judgement.Miss ? missDamage : badDamage;
        }
        else
        {
            combo++;
            if (combo > 1 && comboText != null) StartCoroutine(Punch(comboText.rectTransform, 0.35f, 0.18f));
            hp += hitHeal;
        }
        hp = Mathf.Clamp(hp, 0, maxHp);
        if (music != null)
{
    if (result == Judgement.Bad || result == Judgement.Miss)
    {
        if (wrongSound != null)
            music.PlayOneShot(wrongSound, 0.65f);
    }
    else if (combo > 0 && combo % 3 == 0 && bonusSound != null)
    {
        effectsSource.PlayOneShot(hitSound, 1.5f);
        effectsSource.PlayOneShot(wrongSound, 1.5f);
        effectsSource.PlayOneShot(bonusSound, 1.5f);
    }
}

        ShowJudgement(result);
        UpdateUI();

        if (hp <= 0) Finish(false);
    }

    private void PlayHitEffect(Vector3 position)
    {
        if (hitEffectTemplate == null) return;

        ChimneyArrivalEffect effect = Instantiate(hitEffectTemplate, position, Quaternion.identity);
        effect.gameObject.SetActive(true);
        effect.PlayEffect();
        Destroy(effect.gameObject, 3f);
    }

    // 집이나 콤보 글자를 잠깐 키웠다 되돌린다. 이미 튀는 중이면 겹치지 않게 건너뛴다.
    private IEnumerator Punch(Transform target, float amount, float duration)
    {
        if (!punching.Add(target)) yield break;

        Vector3 baseScale = target.localScale;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            target.localScale = baseScale * (1f + amount * Mathf.Sin(t / duration * Mathf.PI));
            yield return null;
        }
        target.localScale = baseScale;
        punching.Remove(target);
    }

    private void ShowJudgement(Judgement result)
    {
        if (judgementRoutine != null) StopCoroutine(judgementRoutine);
        judgementRoutine = StartCoroutine(ShowJudgementRoutine((int)result));
    }

    private IEnumerator ShowJudgementRoutine(int index)
    {
        // 같은 판정이 연속으로 나와도 애니메이션이 다시 재생되도록 모두 껐다가 켠다.
        for (int i = 0; i < judgementImages.Length; i++)
        {
            if (judgementImages[i] != null) judgementImages[i].SetActive(false);
        }
        if (index < judgementImages.Length && judgementImages[index] != null)
            judgementImages[index].SetActive(true);

        yield return new WaitForSeconds(judgementShowTime);

        if (index < judgementImages.Length && judgementImages[index] != null)
            judgementImages[index].SetActive(false);
        judgementRoutine = null;
    }

    private void UpdateUI()
    {
        if (scoreText != null) scoreText.text = score.ToString("N0");
        if (comboText != null) comboText.text = combo > 1 ? $"{combo} COMBO" : "";
        if (hpSlider != null) hpSlider.value = hp;
    }

    private IEnumerator FadeOutMusic()
    {
        float start = music.volume;
        for (float t = 0f; t < musicFadeTime; t += Time.unscaledDeltaTime)
        {
            music.volume = Mathf.Lerp(start, 0f, t / musicFadeTime);
            yield return null;
        }
        music.Stop();
        music.volume = start;
    }

    private void Finish(bool cleared)
    {
        if (state == State.Finished) return;
        state = State.Finished;

        if (!cleared && music != null) music.Stop();
        else if (music != null && music.isPlaying) StartCoroutine(FadeOutMusic());
        if (playUI != null) playUI.SetActive(false);
        if (clearImage != null) clearImage.SetActive(cleared);
        if (overImage != null) overImage.SetActive(!cleared);

        if (cleared) clearedStages[stageNumber] = (score, (int[])counts.Clone());

        if (endingUI != null)
        {
            endingUI.SetCleared(cleared);
            if (cleared && isFinalStage)
            {
                // 마지막 스테이지는 전체 합계
                int totalScore = 0;
                int[] total = new int[counts.Length];
                foreach (var stage in clearedStages.Values)
                {
                    totalScore += stage.score;
                    for (int i = 0; i < total.Length; i++) total[i] += stage.counts[i];
                }
                endingUI.ShowResult(total[0], total[1], total[2], total[3], total[4], totalScore);
            }
            else
            {
                endingUI.ShowResult(counts[0], counts[1], counts[2], counts[3], counts[4], score);
            }
        }
        else
        {
            Debug.LogWarning("Ending UI가 비어 있습니다.", this);
        }
    }
}
