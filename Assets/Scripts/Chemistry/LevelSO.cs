using System.Collections.Generic;
using UnityEngine;

namespace MolecularLab.Chemistry
{
    [CreateAssetMenu(menuName = "MolecularLab/Level", fileName = "Level", order = 5)]
    public class LevelSO : ScriptableObject
    {
        [SerializeField] private string title = "";
        [SerializeField, TextArea(2, 6)] private string instructions = "";
        [SerializeField] private List<ReactionRecipeSO.CompoundCount> stage1 = new List<ReactionRecipeSO.CompoundCount>();
        [SerializeField] private ReactionRecipeSO stage2;
        [SerializeField] private LevelSO nextLevel;
        [SerializeField] private CompoundSO missingCompound;
        [SerializeField] private List<CompoundSO> distractors = new List<CompoundSO>();
        [SerializeField] private string puzzleHint = "";

        public string Title => title;
        public string Instructions => instructions;
        public IReadOnlyList<ReactionRecipeSO.CompoundCount> Stage1 => IsChallenge && stage2 != null ? stage2.Inputs : stage1;
        public ReactionRecipeSO Stage2 => stage2;
        public LevelSO NextLevel => nextLevel;
        public bool IsChallenge => missingCompound != null;
        public bool MissingProduct
        {
            get
            {
                if (IsChallenge && stage2)
                    foreach (var term in stage2.Outputs)
                        if (term.compound == missingCompound) return true;
                return false;
            }
        }

        public CompoundSO MissingCompound => missingCompound;
        public IReadOnlyList<CompoundSO> Distractors => distractors;
        public string PuzzleHint => puzzleHint;
    }
}
