using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace HPCsharp
{
    public static partial class ParallelAlgorithm
    {
        private sealed class CustomDataSortQuantileAndPartitionRadixParallel
        {
            public int startIndex;
            public int length;
        }
        /// <summary>
        /// Not-In-place Radix Sort by Quantile and Parition followed by a Sort of each partition. k = 2 means find the element which splits the array into two parts, k = 4 find two elements which split the array into four parts (quartiles), and so on.
        /// Stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeSorted">array that is to be quantiled in place</param>
        /// <param name="numPartitions">number of ways to split the array. Value between 2 and array.Length</param>
        /// <param name="threshold">threshold for switching to a different algorithm</param>
        public static void SortQuantileAndPartitionRadixNotInPlacePar(this uint[] arrayToBeSorted, int numPartitions, int threshold = 256)
        {
            if (arrayToBeSorted == null)
                throw new ArgumentNullException(nameof(arrayToBeSorted));
            if (arrayToBeSorted.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeSorted.Length), "array length is invalid");
            if (numPartitions < 2 || numPartitions >= arrayToBeSorted.Length)
                throw new ArgumentOutOfRangeException(nameof(numPartitions), "numPartitions is out of bounds. numPartitions must be between 2 and array.Length");

            // Partition the array into numPartitions parts.
            double k_interval = arrayToBeSorted.Length / (double)numPartitions;
            int[] k_integers = new int[numPartitions - 1];
            for (int i = 0; i < k_integers.Length; i++)
                k_integers[i] = (int)Math.Round((i + 1) * k_interval);

            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            uint[] intermediateBuffer = new uint[arrayToBeSorted.Length];

            //HPCsharp.Algorithm.SelectionRadixStableNotInPlaceMsdUIntInner(arrayToBeSorted, 0, arrayToBeSorted.Length, intermediateBuffer, shiftRightAmount, true, k_integers, 0, k_integers.Length, threshold);
            HPCsharp.Algorithm.SelectionAndPartitionRadixStableNotInPlaceMsdUIntInner_MSD(arrayToBeSorted, 0, arrayToBeSorted.Length, intermediateBuffer, shiftRightAmount, k_integers, 0, k_integers.Length, threshold);
#if False
            // Sequential implementation.
            for (int p = 0; p < numPartitions; p++)
            {
                int startIndex = (int)Math.Round(p * k_interval);
                int endIndex = (int)Math.Round((p + 1) * k_interval);
                HPCsharp.Algorithm.SortRadixLsdInner(intermediateBuffer, startIndex, endIndex - startIndex, arrayToBeSorted);
                //Array.Sort(intermediateBuffer, startIndex, endIndex - startIndex);
                Array.Copy(intermediateBuffer, arrayToBeSorted, arrayToBeSorted.Length);
            }
#else
            // Parallel implementation.
            // Sort each partition in parallel. intermediateBuffer contains the partitioned array.
            Task[] taskArray = new Task[numPartitions];
            for (int p = 0; p < numPartitions; p++)
            {
                int startIndex = (int)Math.Round(p * k_interval);
                int endIndex = (int)Math.Round((p + 1) * k_interval);
                taskArray[p] = Task.Factory.StartNew((System.Object obj) =>
                {
                    CustomDataSortQuantileAndPartitionRadixParallel data = obj as CustomDataSortQuantileAndPartitionRadixParallel;

                    HPCsharp.Algorithm.SortRadixLsdInner(intermediateBuffer, data.startIndex, data.length, arrayToBeSorted);
                },
                new CustomDataSortQuantileAndPartitionRadixParallel() { startIndex = startIndex, length = endIndex - startIndex }
                );
            }
            Task.WaitAll(taskArray);

            Array.Copy(intermediateBuffer, arrayToBeSorted, arrayToBeSorted.Length);
#endif
        }
    }
}
