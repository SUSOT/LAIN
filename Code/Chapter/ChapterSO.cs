using UnityEngine;
using Work.LCM._01_Scripts.Save;

namespace Work.LCM._01_Scripts.Chapter
{
    [CreateAssetMenu(fileName = "Chapter", menuName = "SO/Chapter/ChapterSO", order = 0)]
    public class ChapterSO : ScriptableObject
    {
        [field: SerializeField] public string chapterSceneName { get; private set; }
        [field: SerializeField] public int chapterIndex { get; private set; }
        public bool IsClearedChapter { get; private set; } = false;

        private void OnEnable()
        {
            RefreshClearState();
        }

        public void RefreshClearState()
        {
            ChapterSaveData data = SaveSystem.Load(SaveKeys.Chapter, new ChapterSaveData());

            IsClearedChapter = false;
            if (data == null || data.chapters == null || data.chapters.Count <= chapterIndex) return;

            IsClearedChapter = data.chapters[chapterIndex].chapterCleared;
            Debug.Log(chapterIndex + "번째 스테이지 클리어 여부 : " + IsClearedChapter);
        }
    }
}
