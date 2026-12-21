# Chapter 2 · Missing Formulas

Students revisit the ten experiments they already know. This time they predict one missing substance, then test their answer by building the reactants and running the reaction.

[Chapter selector](Select.png) · [Water puzzle](Question.png) · [Try again](Retry.png) · [Correct answer](Solved.png) · [Final puzzle](FinalQuestion.png)

## How a level plays

1. **Unlock the chapter.** The selector shows independent counts for Build Molecules and Missing Formulas. A student with all ten original checkmarks can start Level 11 immediately. A locked chapter explains the requirement.
2. **Read the equation.** Keep the coefficients visible and replace one formula with a question mark. Label the sides “What goes in” and “What comes out”. The selector previews a known substance so the model and title keep the answer hidden.
3. **Choose a formula.** Three shuffled cards pair names and formulas with diagrams. The student can try again without losing progress. A red message explains what to count. The same tip is available through Hint or after 30 seconds of inactivity.
4. **Check the prediction.** The correct formula appears in mint. The student can study the complete equation, then choose **Start experiment** to open the familiar bench.
5. **Run the reaction.** The periodic table, small chamber, transfers and reaction work as in Chapter 1. Only a successful reaction earns a checkmark. Reset and Replay begin with the question again.

## Question sequence

The two kinds of blanks alternate. Students start with one element, then account for coefficients, multiple products and larger formulas. A number before a question mark tells the student how many copies of the missing substance there are.

| Level | Student sees | Answer | What to count |
| --- | --- | --- | --- |
| 11 | H₂ + ? → 2HCl | Cl₂ | One chlorine in each product molecule |
| 12 | 2H₂ + O₂ → 2? | H₂O | Four hydrogen and two oxygen atoms split equally |
| 13 | N₂ + 3? → 2NH₃ | H₂ | Six hydrogen atoms in three groups |
| 14 | 2CO + O₂ → 2? | CO₂ | Oxygen from both reactants |
| 15 | ? + 3H₂ → CH₄ + H₂O | CO | Carbon and oxygen in different products |
| 16 | 4Fe + 3O₂ → 2? | Fe₂O₃ | Four iron and six oxygen atoms in two formula units |
| 17 | ? + 2O₂ → CO₂ + 2H₂O | CH₄ | Carbon in carbon dioxide and hydrogen in both waters |
| 18 | CO₂ + H₂O → ? | H₂CO₃ | Every atom goes into one product molecule |
| 19 | S + ? → SO₂ | O₂ | Both oxygen atoms in sulfur dioxide |
| 20 | 6CO₂ + 6H₂O → ? + 6O₂ | C₆H₁₂O₆ | Oxygen remaining after six oxygen molecules are accounted for |

## Maintaining the chapter

Each [level asset](../../Assets/ScriptableObjects/Levels) points to a [reaction recipe](../../Assets/ScriptableObjects/Recipes). The equation and bench take their counts from that same recipe. A challenge adds one missing compound, two distinct alternatives and a counting hint. Keep level asset names stable because they identify local saves.

When editing a puzzle, check that exactly one card conserves all atoms and that the preview and hint leave the answer for the student. Test a new save, an incomplete Chapter 1 save and a completed Chapter 1 save. Try the wrong card, Hint and the correct card, then complete the experiment, replay it and return to Levels. Confirm that leaving after the puzzle alone earns no checkmark.

## Verification

Unity 6000.3.9f1 Play Mode covered the chapter boundary, all ten questions and reactions, wrong answers, hints, reset and replay. A separate macOS test player completed Levels 1–20 in order from Enter Lab using isolated progress keys. A windowed run at 1280 × 720 checked pointer targets and keyboard navigation through the selector, a wrong answer, a correct answer and Start experiment. The local release build excludes the test drivers.
