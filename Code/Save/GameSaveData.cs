using System;
using System.Collections.Generic;
using Work.LCM._01_Scripts.Chapter;

namespace Work.LCM._01_Scripts.Save
{
    // 반드시 SaveKeys에 적은 string + SaveData로 클래스 이름 정하기
    [Serializable]
    public class ChapterSaveData
    {
        public List<ChapterProgress> chapters = new();
    }
}
