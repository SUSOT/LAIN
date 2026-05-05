using System;
using System.Collections;
using System.Collections.Generic;
using Game.Players;
using Unity.Cinemachine;
using UnityEngine;
using Work.KJY._01_Scripts.Events;
using Work.LCM._01_Scripts.Chapter;
using Work.LCM._01_Scripts.Core;
using Work.LCM._01_Scripts.Events;
using Work.LCM._01_Scripts.Save;

namespace Work.LCM._01_Scripts.Stage
{
    public class StageManager : MonoBehaviour
    {
        private enum StageState
        {
            Idle,
            Transitioning,
            ChapterClearing
        }

        private enum StageTransitionType
        {
            Gate,
            Button
        }

        [Serializable]
        private class StageSlot
        {
            public Stage stage;
            public StageCollider stageCollider;
        }

        [Header("Stage")]
        [SerializeField] private int chapterNumber;
        [SerializeField] private List<StageSlot> stages = new();

        [Header("Camera")]
        [SerializeField] private float arriveDistance = 0.05f;
        [SerializeField] private float arriveMinSeconds = 0.15f;
        [SerializeField] private float gateReactivateDelay = 1f;

        [Header("Event")]
        [SerializeField] private GameEventChannelSO stageEvent;
        [SerializeField] private GameEventChannelSO layerEvent;
        [SerializeField] private GameEventChannelSO fadeEvent;
        [SerializeField] private GameEventChannelSO playerEvent;

        [Header("Scene Info")]
        [SerializeField] private string chapterScene;

        private const int ActiveCameraPriority = 100;
        private const int InactiveCameraPriority = 0;

        private bool[] _stageClearedStates = Array.Empty<bool>();
        private int _currentStageIndex = -1;
        private int _clearedStageIndex = -1;
        private bool _chapterCleared;
        private bool _chapterClearStarted;
        private bool _gateInputLocked;
        private StageState _state = StageState.Idle;
        private Coroutine _transitionRoutine;
        private Coroutine _gateUnlockRoutine;
        private Camera _mainCamera;

        private int StageCount => stages?.Count ?? 0;
        private bool HasStages => StageCount > 0;

        private void Awake()
        {
            _mainCamera = Camera.main;
            RegisterEvents();
            InitializeStages();
        }

        private void Start()
        {
            PublishStageCountEvent();
            PublishPlayerSpawnPoint(_currentStageIndex);
            PublishStageClearStateEvent();
        }

        private void OnDisable()
        {
            UnregisterEvents();
            StopTransition();
            StopGateUnlockRoutine();
            _gateInputLocked = false;
        }

        public void RequestMoveToStage(int targetIndex)
        {
            if (!CanReceiveGateMoveRequest())
                return;

            if (IsChapterClearRequest(targetIndex))
            {
                TryClearChapter();
                return;
            }

            if (!CanMoveToNextStage(targetIndex))
                return;

            MarkStageCleared(_currentStageIndex);
            PublishStageClearStateEvent();
            StartTransition(targetIndex, StageTransitionType.Gate);
        }

        public void RequestMoveFromGate(int boundaryIndex)
        {
            if (!HasStages || _gateInputLocked)
                return;

            if (!IsValidStageIndex(boundaryIndex))
                return;

            RequestMoveToStage(boundaryIndex + 1);
        }

        private void RegisterEvents()
        {
            if (stageEvent != null)
                stageEvent.AddListener<ChangeStageEvent>(HandleChangeStage);
            else
                Debug.LogWarning("stageEvent가 null입니다.", this);
        }

        private void UnregisterEvents()
        {
            if (stageEvent != null)
                stageEvent.RemoveListener<ChangeStageEvent>(HandleChangeStage);
        }

        private void InitializeStages()
        {
            if (!HasStages)
                return;

            InitializeStageColliders();
            ResetRuntimeProgress();
            _state = StageState.Idle;
            _currentStageIndex = GetStartStageIndex();

            ActivateOnlyStage(_currentStageIndex);
            ResetAllStageColliders();
            SnapMainCameraToStage(_currentStageIndex);
            RequestLayerRefresh();
        }

        private void InitializeStageColliders()
        {
            for (int i = 0; i < StageCount; i++)
                GetStageCollider(i)?.Initialize(this, i);
        }

        private void HandleChangeStage(ChangeStageEvent evt)
        {
            if (evt == null || !HasStages || _state == StageState.ChapterClearing)
                return;

            int targetIndex = Mathf.Clamp(evt.StageIndex, 0, StageCount - 1);
            if (!CanMoveByButton(targetIndex))
                return;

            StopTransition();
            StartTransition(targetIndex, StageTransitionType.Button);
            playerEvent?.RaiseEvent(PlayerEvents.ResetPlayerEvent);
        }

        private void StartTransition(int targetIndex, StageTransitionType transitionType)
        {
            if (!CanStartTransition(targetIndex))
                return;

            PublishPlayerSpawnPoint(targetIndex);

            if (transitionType == StageTransitionType.Button)
                ActivateStageRange(_currentStageIndex, targetIndex);
            else
                SetStageActive(targetIndex, true);

            int previousStageIndex = _currentStageIndex;
            _currentStageIndex = targetIndex;
            _state = StageState.Transitioning;

            stageEvent?.RaiseEvent(StageEvent.StageTransitionStartedEvent.Initialize(previousStageIndex, targetIndex));

            ResetAllStageColliders();
            LockGateInput();
            SetCameraPriority(targetIndex);

            _transitionRoutine = StartCoroutine(WaitForCameraArrival(targetIndex, () => CompleteTransition(transitionType)));
        }

        private void CompleteTransition(StageTransitionType transitionType)
        {
            ActivateOnlyStage(_currentStageIndex);

            if (transitionType == StageTransitionType.Button)
                stageEvent?.RaiseEvent(StageEvent.StageResetEvent);
            else
                RequestLayerRefresh();

            UnlockGateInput();
            stageEvent?.RaiseEvent(StageEvent.StageTransitionEndEvent);

            if (transitionType == StageTransitionType.Gate)
                SaveProgress();

            _transitionRoutine = null;
            _state = StageState.Idle;
        }

        private void StopTransition()
        {
            if (_transitionRoutine != null)
            {
                StopCoroutine(_transitionRoutine);
                _transitionRoutine = null;
            }

            if (_state == StageState.Transitioning)
                _state = StageState.Idle;

            UnlockGateInput(true);
        }

        private bool CanReceiveGateMoveRequest()
        {
            return HasStages && _state == StageState.Idle && _transitionRoutine == null;
        }

        private bool CanStartTransition(int targetIndex)
        {
            if (!IsValidStageIndex(targetIndex))
                return false;

            if (_state == StageState.ChapterClearing)
                return false;

            if (_currentStageIndex == targetIndex)
                return false;

            return GetStage(targetIndex) != null;
        }

        private bool CanMoveToNextStage(int targetIndex)
        {
            return IsValidStageIndex(_currentStageIndex)
                   && IsValidStageIndex(targetIndex)
                   && targetIndex == _currentStageIndex + 1;
        }

        private bool CanMoveByButton(int targetIndex)
        {
            if (!IsValidStageIndex(targetIndex))
                return false;

            if (targetIndex == _currentStageIndex)
                return false;

            bool[] clearedStates = _stageClearedStates.Length > 0
                ? _stageClearedStates
                : BuildClearedStageStates();

            if (targetIndex >= clearedStates.Length)
                return false;

            bool isFirstStage = targetIndex == 0;
            bool isTargetStageCleared = clearedStates[targetIndex];
            bool isPreviousStageCleared = targetIndex > 0 && clearedStates[targetIndex - 1];

            return isFirstStage || isTargetStageCleared || isPreviousStageCleared;
        }

        private bool IsChapterClearRequest(int targetIndex)
        {
            return targetIndex == StageCount && _currentStageIndex == StageCount - 1;
        }

        private bool IsValidStageIndex(int stageIndex)
        {
            return stageIndex >= 0 && stageIndex < StageCount;
        }

        private void TryClearChapter()
        {
            if (_chapterCleared || _chapterClearStarted)
                return;

            _state = StageState.ChapterClearing;
            _chapterClearStarted = true;
            MarkStageCleared(_currentStageIndex);
            _chapterCleared = true;
            PublishStageClearStateEvent();
            HandleChapterClear();
        }

        private void ResetRuntimeProgress()
        {
            _clearedStageIndex = -1;
            _chapterCleared = false;
            _chapterClearStarted = false;
        }

        private int GetStartStageIndex()
        {
            if (!HasStages)
                return -1;

            return Mathf.Clamp(_clearedStageIndex + 1, 0, StageCount - 1);
        }

        private void MarkStageCleared(int stageIndex)
        {
            if (!IsValidStageIndex(stageIndex))
                return;

            _clearedStageIndex = Mathf.Max(_clearedStageIndex, stageIndex);
            _chapterCleared = _clearedStageIndex >= StageCount - 1;
        }

        private bool[] BuildClearedStageStates()
        {
            if (!HasStages)
                return Array.Empty<bool>();

            bool[] clearedStates = new bool[StageCount];

            for (int i = 0; i < StageCount; i++)
                clearedStates[i] = _chapterCleared || i <= _clearedStageIndex;

            return clearedStates;
        }

        private void ActivateOnlyStage(int activeIndex)
        {
            for (int i = 0; i < StageCount; i++)
                SetStageActive(i, i == activeIndex);
        }

        private void ActivateStageRange(int from, int to)
        {
            int min = Mathf.Clamp(Mathf.Min(from, to), 0, StageCount - 1);
            int max = Mathf.Clamp(Mathf.Max(from, to), 0, StageCount - 1);

            for (int i = min; i <= max; i++)
                SetStageActive(i, true);
        }

        private void SetStageActive(int index, bool active)
        {
            Stage stage = GetStage(index);
            if (stage == null || stage.StageRoot == null)
                return;

            if (stage.StageRoot.activeSelf == active)
                return;

            stage.StageRoot.SetActive(active);
        }

        private void ResetAllStageColliders()
        {
            for (int i = 0; i < StageCount; i++)
                GetStageCollider(i)?.ResetGateTriggers();
        }

        private void LockGateInput()
        {
            StopGateUnlockRoutine();
            _gateInputLocked = true;
        }

        private void UnlockGateInput(bool immediate = false)
        {
            StopGateUnlockRoutine();

            if (!_gateInputLocked)
                return;

            if (immediate || gateReactivateDelay <= 0f)
            {
                _gateInputLocked = false;
                return;
            }

            _gateUnlockRoutine = StartCoroutine(UnlockGateInputAfterDelay());
        }

        private IEnumerator UnlockGateInputAfterDelay()
        {
            yield return new WaitForSeconds(gateReactivateDelay);

            _gateInputLocked = false;
            _gateUnlockRoutine = null;
        }

        private void StopGateUnlockRoutine()
        {
            if (_gateUnlockRoutine == null)
                return;

            StopCoroutine(_gateUnlockRoutine);
            _gateUnlockRoutine = null;
        }

        private void SetCameraPriority(int activeIndex)
        {
            for (int i = 0; i < StageCount; i++)
            {
                CinemachineCamera stageCamera = GetStage(i)?.StageCamera;
                if (stageCamera == null)
                    continue;

                stageCamera.Priority = i == activeIndex ? ActiveCameraPriority : InactiveCameraPriority;
            }
        }

        private void SnapMainCameraToStage(int index)
        {
            SetCameraPriority(index);

            if (_mainCamera == null)
            {
                Debug.LogWarning("메인 카메라를 찾을 수 없습니다.");
                return;
            }

            CinemachineCamera stageCamera = GetStage(index)?.StageCamera;
            if (stageCamera == null)
                return;

            Vector3 position = stageCamera.transform.position;
            _mainCamera.transform.position = new Vector3(position.x, position.y, _mainCamera.transform.position.z);
        }

        private IEnumerator WaitForCameraArrival(int targetIndex, Action onDone)
        {
            if (_mainCamera == null)
            {
                Debug.LogWarning("메인 카메라를 찾을 수 없습니다.");
                onDone?.Invoke();
                yield break;
            }

            CinemachineCamera stageCamera = GetStage(targetIndex)?.StageCamera;
            if (stageCamera == null)
            {
                Debug.LogWarning("스테이지 카메라를 찾을 수 없습니다.");
                onDone?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            Vector3 targetCameraPosition = stageCamera.transform.position;
            Vector2 targetPosition = new Vector2(targetCameraPosition.x, targetCameraPosition.y);

            while (true)
            {
                elapsed += Time.deltaTime;

                Vector3 currentPosition = _mainCamera.transform.position;
                float distance = Vector2.Distance(new Vector2(currentPosition.x, currentPosition.y), targetPosition);

                if (elapsed >= arriveMinSeconds && distance <= Mathf.Max(0.0001f, arriveDistance))
                    break;

                yield return null;
            }

            onDone?.Invoke();
        }

        private void RequestLayerRefresh()
        {
            layerEvent?.RaiseEvent(LayerEvent.RequestLayerSyncEvent.Initialize(true));
        }

        private void HandleChapterClear()
        {
            SaveProgress();

            if (string.IsNullOrWhiteSpace(chapterScene))
            {
                Debug.LogWarning("다음 씬 이름이 설정되지 않았습니다.");
                return;
            }

            fadeEvent?.RaiseEvent(FadeEvent.CircleFadeIn.Initialize(1f, chapterScene));
        }

        private void SaveProgress()
        {
            ChapterSaveData data = SaveSystem.Load(SaveKeys.Chapter, new ChapterSaveData());
            EnsureChapterSlot(data, chapterNumber);

            ChapterProgress progress = data.chapters[chapterNumber];
            if (progress == null)
            {
                progress = new ChapterProgress();
                data.chapters[chapterNumber] = progress;
            }

            progress.clearedStageIndex = _clearedStageIndex;
            progress.chapterCleared = _chapterCleared;

            SaveSystem.Save(SaveKeys.Chapter, data);
        }

        private static void EnsureChapterSlot(ChapterSaveData data, int index)
        {
            data.chapters ??= new List<ChapterProgress>();

            while (data.chapters.Count <= index)
                data.chapters.Add(new ChapterProgress());
        }

        private void PublishStageCountEvent()
        {
            stageEvent?.RaiseEvent(StageEvent.StageCountEvent.Initialize(StageCount));
        }

        private void PublishPlayerSpawnPoint(int stageIndex)
        {
            Stage stage = GetStage(stageIndex);
            if (stage == null)
                return;

            stageEvent?.RaiseEvent(StageEvent.SendPlayerSpawnTrmEvent.Initialize(stage.PlayerSpawnPoint));
        }

        private void PublishStageClearStateEvent()
        {
            if (stageEvent == null)
                return;

            _stageClearedStates = BuildClearedStageStates();
            stageEvent.RaiseEvent(StageEvent.ActiveStageSelectUIEvent.Initialize((bool[])_stageClearedStates.Clone()));
        }

        private Stage GetStage(int index)
        {
            if (!IsValidStageIndex(index))
                return null;

            return stages[index]?.stage;
        }

        private StageCollider GetStageCollider(int index)
        {
            if (!IsValidStageIndex(index))
                return null;

            return stages[index]?.stageCollider;
        }
    }
}
