using UnityEngine;

namespace MolecularLab.Chemistry
{
    internal static class GlucoseStructure
    {
        // A ball-and-stick layout of beta-D-glucopyranose, viewed from negative Z.
        // At C1, C3 and C5 the hydroxyl or hydroxymethyl group faces the viewer.
        // At C2 and C4, the hydroxyl group faces away.
        internal static readonly Vector3[] Positions =
        {
            // C1 through C6. C6 is the carbon in the hydroxymethyl group.
            new Vector3(3.73f, 0.07f, 0.06f),
            new Vector3(2.08f, -1.95f, -0.23f),
            new Vector3(-1.07f, -1.95f, -0.23f),
            new Vector3(-3.10f, 0.04f, 0.13f),
            new Vector3(-1.50f, 1.67f, 0.34f),
            new Vector3(-3.62f, 2.37f, -0.51f),

            // O1 through O6. O5 closes the ring between C5 and C1.
            new Vector3(5.16f, 1.10f, -0.93f),
            new Vector3(2.84f, -3.44f, 0.95f),
            new Vector3(-2.56f, -2.88f, -0.99f),
            new Vector3(-4.75f, -0.65f, 1.03f),
            new Vector3(1.56f, 1.67f, 0.33f),
            new Vector3(-5.25f, 2.87f, -0.71f),

            // One hydrogen on each of C1 through C5, then two on C6.
            new Vector3(5.30f, -0.86f, 0.96f),
            new Vector3(1.37f, -0.33f, -1.07f),
            new Vector3(-0.26f, -3.60f, 0.76f),
            new Vector3(-4.65f, 1.12f, -0.82f),
            new Vector3(-1.11f, -0.18f, 1.11f),
            new Vector3(-3.77f, 4.10f, 0.09f),
            new Vector3(-2.26f, 3.35f, -0.79f),

            // The five hydroxyl hydrogens on O1, O2, O3, O4 and O6.
            new Vector3(6.55f, 1.03f, -1.11f),
            new Vector3(4.30f, -3.52f, 0.80f),
            new Vector3(-3.35f, -4.10f, -0.93f),
            new Vector3(-5.64f, -1.81f, 0.86f),
            new Vector3(-6.55f, 2.17f, -0.70f)
        };

        internal static readonly (int first, int second)[] Bonds =
        {
            // Ring, C6, and the five hydroxyl oxygens.
            (0, 1), (1, 2), (2, 3), (3, 4), (4, 10), (10, 0),
            (4, 5), (0, 6), (1, 7), (2, 8), (3, 9), (5, 11),

            // Carbon-bound and oxygen-bound hydrogens.
            (0, 12), (1, 13), (2, 14), (3, 15), (4, 16), (5, 17), (5, 18),
            (6, 19), (7, 20), (8, 21), (9, 22), (11, 23)
        };
    }
}
