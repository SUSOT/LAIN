using UnityEngine;
using Work.LCM._01_Scripts.Core;

namespace Work.LCM._01_Scripts.Events
{
    public static class StageEvent
    {
        public static readonly ChangeStageEvent ChangeStageEvent = new ChangeStageEvent();
        public static readonly ActiveStageSelectUIEvent ActiveStageSelectUIEvent = new ActiveStageSelectUIEvent();
        public static readonly StageTransitionStartedEvent StageTransitionStartedEvent = new StageTransitionStartedEvent();
        public static readonly StageTransitionEndEvent StageTransitionEndEvent = new StageTransitionEndEvent();
        public static readonly SendPlayerSpawnTrmEvent SendPlayerSpawnTrmEvent = new SendPlayerSpawnTrmEvent();
        public static readonly StageResetEvent StageResetEvent = new StageResetEvent();
        public static readonly StageCountEvent StageCountEvent = new StageCountEvent();
    }

    public class ChangeStageEvent : GameEvent
    {
        public int StageIndex;

        public ChangeStageEvent Initialize(int stageIndex)
        {
            StageIndex = stageIndex;
            return this;
        }
    }

    public class ActiveStageSelectUIEvent : GameEvent
    {
        public bool[] ClearedStages;

        public ActiveStageSelectUIEvent Initialize(bool[] clearedStages)
        {
            ClearedStages = clearedStages;
            return this;
        }
    }

    public class StageTransitionStartedEvent : GameEvent
    {
        public int FromStageIndex;
        public int ToStageIndex;

        public StageTransitionStartedEvent Initialize(int fromStageIndex, int toStageIndex)
        {
            FromStageIndex = fromStageIndex;
            ToStageIndex = toStageIndex;
            return this;
        }
    }
    
    public class StageTransitionEndEvent : GameEvent
    {
    }

    public class SendPlayerSpawnTrmEvent : GameEvent
    {
        public Transform PlayerTrm;

        public SendPlayerSpawnTrmEvent Initialize(Transform playerTrm)
        {
            PlayerTrm = playerTrm;
            return this;
        }
    }

    public class StageResetEvent : GameEvent
    {
    }

    public class StageCountEvent : GameEvent
    {
        public int StageCount;

        public StageCountEvent Initialize(int stageCount)
        {
            StageCount = stageCount;
            return this;
        }
    }
}
