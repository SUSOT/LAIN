using System.Collections.Generic;
using UnityEngine;

namespace Work.LCM._01_Scripts.Chapter
{
    [CreateAssetMenu(fileName = "Chapter", menuName = "SO/Chapter/ChapterListSO", order = 0)]
    public class ChapterListSO : ScriptableObject
    {
        [field: SerializeField] public List<ChapterSO> Chapters { get; private set; }
    }
}