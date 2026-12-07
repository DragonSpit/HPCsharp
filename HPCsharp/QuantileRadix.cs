// TODO: Pythod has several Quantile methods, which produce surprising results - more like a Selection interface. It seems like two interfaces are needed, one that returns the k-th index, and the other which partitions the array into quantiles.
//       Add Python-style Quantile interface to this algorithm, where the user can specify a quantile value between 0 and 1, and the algorithm will compute the corresponding k-th index based on the array length and the specified quantile value. This will allow users to easily find quantiles without needing to manually calculate the k-th index.
//       Add Python-style Quantile interface to this algorithm, where the user can specify a quantile value between 0 and 1, and the algorithm will compute the corresponding k-th index based on the array length and the specified quantile value. This will allow users to easily find quantiles without needing to manually calculate the k-th index.
//       Add Python-style Quantile interface where the user specifies the number of quantiles to compute, and the algorithm will compute the corresponding k-th indexes based on the array length and the specified number of quantiles. This will allow users to easily find multiple quantiles without needing to manually calculate the k-th indexes.
// TODO: QuantileAndPartitionRadixMsdUIntInner could potentially be refactored to become an in-place Radix Selection algorithm, which would not permute all the bins when processing the most-significant digit, but instead only permute the bins that contain the k-th elements. This would make the algorithm more efficient for selection problems, as it would avoid unnecessary permutations of bins that do not contain the desired elements.
//       The algorithm could be designed to recursively partition only the relevant bins. Unsure if this would work for in-place algorithm.
// TODO: Add more functions which take an integer k to find values which split the array into k parts.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HPCsharp
{
    public static partial class Algorithm
    {
        private static void QuantileAndPartitionRadixMsdUIntInner(uint[] a, int start, int length, int shiftRightAmount, Int32[] k, int kStart, int kLength, Action<uint[], int, int> baseCaseInPlaceSort, int threshold = 1024)
        {
            if (length < threshold)
            {
                baseCaseInPlaceSort(a, start, length);
                return;
            }
            int last = start + length - 1;
            const uint bitMask = PowerOfTwoRadix - 1;

            var count = HPCsharp.Algorithm.HistogramOneByteComponentConstantOptimized(a, start, last, shiftRightAmount);

            var startOfBin = new int[PowerOfTwoRadix + 1];
            var endOfBin = new int[PowerOfTwoRadix];
            int nextBin = 1;
            startOfBin[0] = endOfBin[0] = start; startOfBin[PowerOfTwoRadix] = -1;         // sentinal
            for (int i = 1; i < PowerOfTwoRadix; i++)
                startOfBin[i] = endOfBin[i] = startOfBin[i - 1] + count[i - 1];

            for (int _current = start; _current <= last;)
            {
                uint digit;
                uint current_element = a[_current];  // get the compiler to recognize that a register can be used for the loop instead of a[_current] memory location
                while (endOfBin[digit = (current_element >> shiftRightAmount) & bitMask] != _current)
                    (a[endOfBin[digit]], current_element) = (current_element, a[endOfBin[digit]++]);
                a[_current] = current_element;

                endOfBin[digit]++;
                while (endOfBin[nextBin - 1] == startOfBin[nextBin]) nextBin++;   // skip over empty and full bins, when the end of the current bin reaches the start of the next bin
                _current = endOfBin[nextBin - 1];
            }
            if (shiftRightAmount > 0)          // end recursion when all the bits have been processes
            {
                if (shiftRightAmount >= Log2ofPowerOfTwoRadix) shiftRightAmount -= Log2ofPowerOfTwoRadix;
                else shiftRightAmount = 0;

                for (int bin = 0, kIndex = kStart; bin < PowerOfTwoRadix && kIndex < (kStart + kLength); bin++)
                {
                    // Recurse only into a bin which contains one or more of the k[] elements
                    if (startOfBin[bin] <= endOfBin[bin] && k[kIndex] >= startOfBin[bin] && k[kIndex] < endOfBin[bin])
                    {
                        int kNewStart = kIndex++;
                        int kNewLength = 1; // at least one of the k[] elements is in this bin. Determine if more k[] element are in this bin, and pass them into the recursive call for this bin.
                        for (; kIndex < (kStart + kLength); kIndex++)
                        {
                            if (k[kIndex] >= startOfBin[bin] && k[kIndex] < endOfBin[bin])
                                kNewLength++;
                            else break;
                        }
                        QuantileAndPartitionRadixMsdUIntInner(a, startOfBin[bin], endOfBin[bin] - startOfBin[bin], shiftRightAmount, k, kNewStart, kNewLength, baseCaseInPlaceSort);
                    }
                }
            }
        }

        private static void QuantileAndPartitionRadixMsdUIntInner(ulong[] a, int start, int length, int shiftRightAmount, Int32[] k, int kStart, int kLength, Action<ulong[], int, int> baseCaseInPlaceSort, int threshold = 48)
        {
            if (length < threshold)
            {
                baseCaseInPlaceSort(a, start, length);
                return;
            }
            int last = start + length - 1;
            const uint bitMask = PowerOfTwoRadix - 1;

            var count = HPCsharp.Algorithm.HistogramOneByteComponent(a, start, last, shiftRightAmount);

            var startOfBin = new int[PowerOfTwoRadix + 1];
            var endOfBin = new int[PowerOfTwoRadix];
            int nextBin = 1;
            startOfBin[0] = endOfBin[0] = start; startOfBin[PowerOfTwoRadix] = -1;         // sentinal
            for (int i = 1; i < PowerOfTwoRadix; i++)
                startOfBin[i] = endOfBin[i] = startOfBin[i - 1] + count[i - 1];

            for (int _current = start; _current <= last;)
            {
                uint digit;
                ulong current_element = a[_current];  // get the compiler to recognize that a register can be used for the loop instead of a[_current] memory location
                while (endOfBin[digit = (uint)(current_element >> shiftRightAmount) & bitMask] != _current)
                {
                    ulong temp = a[endOfBin[digit]];
                    a[endOfBin[digit]++] = current_element;
                    current_element = temp;
                }
                a[_current] = current_element;

                endOfBin[digit]++;
                while (endOfBin[nextBin - 1] == startOfBin[nextBin]) nextBin++;   // skip over empty and full bins, when the end of the current bin reaches the start of the next bin
                _current = endOfBin[nextBin - 1];
            }
            if (shiftRightAmount > 0)          // end recursion when all the bits have been processes
            {
                if (shiftRightAmount >= Log2ofPowerOfTwoRadix) shiftRightAmount -= Log2ofPowerOfTwoRadix;
                else shiftRightAmount = 0;

                // TODO: Instead of iterating over all bins, we can iterate only over the unique digits present in kDigits to optimize the recursion.
                // TODO: One way to do this is to sort kDigits and then iterate over the unique values, or use a HashSet to get unique digits.
                for (int bin = 0, kIndex = kStart; bin < PowerOfTwoRadix && kIndex < (kStart + kLength); bin++)
                {
                    // Recurse only into a bin which contains one or more of the k[] elements
                    if (startOfBin[bin] <= endOfBin[bin] && k[kIndex] >= startOfBin[bin] && k[kIndex] < endOfBin[bin])
                    {
                        int kNewStart = kIndex++;
                        int kNewLength = 1; // at least one of the k[] elements is in this bin. Determine if more k[] element are in this bin, and pass them into the recursive call for this bin.
                        for (; kIndex < (kStart + kLength); kIndex++)
                        {
                            if (k[kIndex] >= startOfBin[bin] && k[kIndex] < endOfBin[bin])
                                kNewLength++;
                            else break;
                        }
                        QuantileAndPartitionRadixMsdUIntInner(a, startOfBin[bin], endOfBin[bin] - startOfBin[bin], shiftRightAmount, k, kNewStart, kNewLength, baseCaseInPlaceSort);
                    }
                }
            }
        }
        /// <summary>
        /// In-place Quantile and Partition by the k-th index in an array. For example, if k = 8 for an array of length 10, the 8th element will be in its final sorted position,
        /// and all elements less than it will be to the left, and all elements greater than it will be to the right.
        /// Not a stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be quantiled in place</param>
        /// <param name="k">Index to be used as the quantiling element. The value of the arrayToBeQuantiled[k] will not be used for quantiling.</param>
        /// <param name="threshold">for array size smaller than threshold Array.Sort will be used instead of MSD Radix Sort like algorithm</param>
        public static void QuantileAndPartitionRadix(this uint[] arrayToBeQuantiled, double k, Int32 threshold = 1024)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length is invalid");
            if (k < 0 || k >= arrayToBeQuantiled.Length)
                throw new ArgumentOutOfRangeException(nameof(k), "k is out of array bounds");
            int k_integer = (int)Math.Round(k * (arrayToBeQuantiled.Length - 1));
            Int32[] kArray = new Int32[1] { k_integer };
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            QuantileAndPartitionRadixMsdUIntInner(arrayToBeQuantiled, 0, arrayToBeQuantiled.Length, shiftRightAmount, kArray, 0, kArray.Length, Array.Sort, threshold);
        }
        /// <summary>
        /// In-place Quantile and Partition by the k-th index in an array. For example, if start = 2 and k = 8 for an array of length 10, the 8th element will be in its final sorted position,
        /// and the elements 2 to 7 will be less than it, and element 9 will be greater than it. Only elements in the range of start to (start + length - 1) will be rearranged. The rest of the array will not be changed.
        /// Not a stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be quantiled in place</param>
        /// <param name="start">starting index of the subarray</param>
        /// <param name="length">length of the subarray</param>
        /// <param name="k">Index to be used as the quantiling element. The value of the arrayToBeQuantiled[k] will not be used for quantiling.</param>
        /// <param name="threshold">for array size smaller than threshold Array.Sort will be used instead of MSD Radix Sort like algorithm</param>
        public static void QuantileAndPartitionRadix(this uint[] arrayToBeQuantiled, Int32 start, Int32 length, double k, Int32 threshold = 1024)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (arrayToBeQuantiled.Length <= 0 || length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length or length is invalid");
            int shiftRightAmount = sizeof(uint) * 8 - Log2ofPowerOfTwoRadix;
            if (k < 0.0 || k > 1.0)
                throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");
            int endInclusive = start + length - 1;
            if (k < start || k > endInclusive)
                throw new ArgumentOutOfRangeException(nameof(k), "k is out of start to end bounds");
            int k_integer = (int)Math.Round(k * (arrayToBeQuantiled.Length - 1));
            Int32[] kArray = new Int32[1] { k_integer };
            // Insertion Sort or Heap Sort could be passed in as another base case since they are both in-place
            QuantileAndPartitionRadixMsdUIntInner(arrayToBeQuantiled, start, length, shiftRightAmount, kArray, 0, kArray.Length, Array.Sort, threshold);
        }
        /// <summary>
        /// In-place Quantile using Radix by the k[]-th indexes in an array.
        /// Not a stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be quantiled in place</param>
        /// <param name="k">array of indexes of the desired elements to be quantiled by, in ascending order</param>
        /// <param name="threshold">for array size smaller than threshold Array.Sort will be used instead of MSD Radix Sort like algorithm</param>
        public static void QuantileAndPartitionRadix(this uint[] arrayToBeQuantiled, double[] k, Int32 threshold = 1024)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (k == null)
                throw new ArgumentNullException(nameof(k));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length is invalid");
            if (k.Length > arrayToBeQuantiled.Length)
                throw new ArgumentException("k array length cannot be greater than the array to be quantiled length");
            if (k.Length == 0) return;
            int[] k_integers = new int[k.Length];
            for (int i = 0; i < k.Length; i++)
            {
                if (k[i] is < 0.0 or > 1.0)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");
                if (k[i] is < 0.0 or > 1.0)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");
                if (i > 0 && k[i] < k[i - 1])
                    throw new ArgumentException("k array must be in ascending order");
                k_integers[i] = (int)Math.Round(k[i] * (arrayToBeQuantiled.Length - 1));
            }
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            QuantileAndPartitionRadixMsdUIntInner(arrayToBeQuantiled, 0, arrayToBeQuantiled.Length, shiftRightAmount, k_integers, 0, k_integers.Length, Array.Sort, threshold);
        }
        /// <summary>
        /// In-place Quantile by the k[]-th indexes in an array.
        /// Not a stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be quantiled in place</param>
        /// <param name="start">starting index of the subarray</param>
        /// <param name="length">length of the subarray</param>
        /// <param name="k">array of indexes of the desired elements to be quantiled by, in ascending order</param>
        /// <param name="threshold">for array size smaller than threshold Array.Sort will be used instead of MSD Radix Sort like algorithm</param>
        public static void QuantileAndPartitionRadix(this uint[] arrayToBeQuantiled, Int32 start, Int32 length, double[] k, Int32 threshold = 1024)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (k == null)
                throw new ArgumentNullException(nameof(k));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length or length is invalid");
            if (k.Length > arrayToBeQuantiled.Length)
                throw new ArgumentException("k array length cannot be greater than the array to be selected length");
            if (k.Length == 0 || length <= 0) return;

            int shiftRightAmount = sizeof(uint) * 8 - Log2ofPowerOfTwoRadix;
            int[] k_integers = new int[k.Length];
            for (int i = 0; i < k.Length; i++)
            {
                if (k[i] is < 0.0 or > 1.0)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");
                if (k[i] is < 0.0 or > 1.0)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");
                if (i > 0 && k[i] < k[i - 1])
                    throw new ArgumentException("k array must be in ascending order");
                k_integers[i] = (int)Math.Round(k[i] * (arrayToBeQuantiled.Length - 1));
            }
            // Insertion Sort or Heap Sort could be passed in as another base case since they are both in-place
            QuantileAndPartitionRadixMsdUIntInner(arrayToBeQuantiled, start, length, shiftRightAmount, k_integers, 0, k_integers.Length, Array.Sort, threshold);
        }
        /// <summary>
        /// In-place Quantile. k = 0.0 means the minimum value, k = 1.0 means the maximum value, and k = 0.5 means the median value.
        /// Not a stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be quantiled in place</param>
        /// <param name="k">quantile value between 0.0 and 1.0</param>
        public static uint QuantileRadix(this uint[] arrayToBeQuantiled, double k)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length is invalid");
            if (k is < 0.0 or > 1.0)
                throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");

            int k_integer = (int)Math.Round(k * (arrayToBeQuantiled.Length - 1));
            return SelectRadix(arrayToBeQuantiled, k_integer);
        }
        /// <summary>
        /// In-place Quantile. k = 0.0 means the minimum value, k = 1.0 means the maximum value, and k = 0.5 means the median value.
        /// Not a stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be quantiled in place</param>
        /// <param name="k">an array of quantile values between 0.0 and 1.0</param>
        public static uint[] QuantileRadix(this uint[] arrayToBeQuantiled, double[] k)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length is invalid");
            if (k == null)
                throw new ArgumentNullException(nameof(k));
            int[] k_integers = new int[k.Length];
            for (int i = 0; i < k.Length; i++)
            {
                if (k[i] is < 0.0 or > 1.0)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");
                if (k[i] is < 0.0 or > 1.0)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");
                if (i > 0 && k[i] < k[i - 1])
                    throw new ArgumentException("k array must be in ascending order");
                k_integers[i] = (int)Math.Round(k[i] * (arrayToBeQuantiled.Length - 1));
            }
            return SelectRadix(arrayToBeQuantiled, k_integers);
        }
        /// <summary>
        /// In-place Quantile. k = 2 means find the element which splits the array into two parts, k = 4 find two elements which split the array into four parts (quartiles), and so on.
        /// Not a stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be quantiled in place</param>
        /// <param name="k">number of ways to split the array. Value between 2 and array.Length</param>
        public static uint[] QuantileRadix(this uint[] arrayToBeQuantiled, int k)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length is invalid");
            if (k < 2 || k >= arrayToBeQuantiled.Length)
                throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 2 and array.Length");

            double k_interval = arrayToBeQuantiled.Length / (double)(k - 1);
            int[] k_integers = new int[k - 1];
            for (int i = 0; i < k - 1; i++)
                k_integers[i] = (int)Math.Round((i + 1) * k_interval);
            return SelectRadix(arrayToBeQuantiled, k_integers);
        }
        /// <summary>
        /// Not-in-place Quantile single value. k = 0.0 means the minimum value, k = 1.0 means the maximum value, and k = 0.5 means the median value.
        /// Not a stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be quantiled not in place</param>
        /// <param name="k">quantile value between 0.0 and 1.0</param>
        /// <param name="threshold">for array size smaller than threshold Merge Sort will be used instead</param>
        public static void QuantileRadixNotInPlace(this uint[] arrayToBeQuantiled, double k, int threshold = 256)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length is invalid");
            if (k is < 0.0 or > 1.0)
                throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");

            int k_integer = (int)Math.Round(k * (arrayToBeQuantiled.Length - 1));
            uint[] workBuffer = new uint[arrayToBeQuantiled.Length];
            int[] kArray = new Int32[1] { k_integer };
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            SelectionRadixStableNotInPlaceMsdUIntInner(arrayToBeQuantiled, 0, arrayToBeQuantiled.Length, workBuffer, shiftRightAmount, false, kArray, 0, kArray.Length, threshold);
        }
        /// <summary>
        /// Not-in-place Quantile with an array of quantiles.
        /// A stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be quantiled in place</param>
        /// <param name="k">array of indexes of the desired elements to be quantiled by, in ascending order</param>
        /// <param name="threshold">for array size smaller than threshold Array.Sort will be used instead of MSD Radix Sort like algorithm</param>
        public static void QuantileRadixNotInPlace(this uint[] arrayToBeQuantiled, double[] k, Int32 threshold = 256)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (k == null)
                throw new ArgumentNullException(nameof(k));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length is invalid");
            if (k.Length > arrayToBeQuantiled.Length)
                throw new ArgumentException("k array length cannot be greater than the array to be quantiled length");
            if (k.Length == 0) return;
            int[] k_integers = new int[k.Length];
            for (int i = 0; i < k.Length; i++)
            {
                if (k[i] is < 0.0 or > 1.0)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");
                if (k[i] is < 0.0 or > 1.0)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");
                if (i > 0 && k[i] < k[i - 1])
                    throw new ArgumentException("k array must be in ascending order");
                k_integers[i] = (int)Math.Round(k[i] * (arrayToBeQuantiled.Length - 1));
            }
            uint[] workBuffer = new uint[arrayToBeQuantiled.Length];
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            SelectionRadixStableNotInPlaceMsdUIntInner(arrayToBeQuantiled, 0, arrayToBeQuantiled.Length, workBuffer, shiftRightAmount, false, k_integers, 0, k_integers.Length, threshold);
        }
        /// <summary>
        /// Not-In-place Quantile. k = 2 means find the element which splits the array into two parts, k = 4 find two elements which split the array into four parts (quartiles), and so on.
        /// Stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be quantiled in place</param>
        /// <param name="k">number of ways to split the array. Value between 2 and array.Length</param>
        /// <param name="threshold">threshold for switching to a different algorithm</param>
        /// <returns>array of quantile values determined</returns>
        public static uint[] QuantileRadixNotInPlace(this uint[] arrayToBeQuantiled, int k, int threshold = 1024)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length is invalid");
            if (k < 2 || k >= arrayToBeQuantiled.Length)
                throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 2 and array.Length");

            double k_interval = arrayToBeQuantiled.Length / (double)(k - 1);
            int[] k_integers = new int[k - 1];
            for (int i = 0; i < k - 1; i++)
                k_integers[i] = (int)Math.Round((i + 1) * k_interval);
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            uint[] outputBuffer = new uint[arrayToBeQuantiled.Length];
            SelectionRadixStableNotInPlaceMsdUIntInner(arrayToBeQuantiled, 0, arrayToBeQuantiled.Length, outputBuffer, shiftRightAmount, false, k_integers, 0, k_integers.Length, threshold);
            uint[] result = new uint[k_integers.Length];
            for (int i = 0; i < k_integers.Length; i++)
                result[i] = outputBuffer[k_integers[i]];
            return result;
        }
        /// <summary>
        /// Not-in-place Quantile single value. k = 0.0 means the minimum value, k = 1.0 means the maximum value, and k = 0.5 means the median value.
        /// Not a stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be quantiled not in place</param>
        /// <param name="k">quantile value between 0.0 and 1.0</param>
        /// <param name="threshold">for array size smaller than threshold Merge Sort will be used instead</param>
        public static uint[] QuantileAndPartitionRadixNotInPlace(this uint[] arrayToBeQuantiled, double k, int threshold = 256)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length is invalid");
            if (k is < 0.0 or > 1.0)
                throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");

            int k_integer = (int)Math.Round(k * (arrayToBeQuantiled.Length - 1));
            uint[] outputBuffer = new uint[arrayToBeQuantiled.Length];
            int[] kArray = new Int32[1] { k_integer };
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            SelectionAndPartitionRadixStableNotInPlaceMsdUIntInner_MSD(arrayToBeQuantiled, 0, arrayToBeQuantiled.Length, outputBuffer, shiftRightAmount, kArray, 0, kArray.Length, threshold);
            return outputBuffer;
        }
        /// <summary>
        /// Not-in-place Quantile with an array of quantiles.
        /// A stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be quantiled in place</param>
        /// <param name="k">array of indexes of the desired elements to be quantiled by, in ascending order</param>
        /// <param name="threshold">for array size smaller than threshold Array.Sort will be used instead of MSD Radix Sort like algorithm</param>
        public static uint[] QuantileAndPartitionRadixNotInPlace(this uint[] arrayToBeQuantiled, double[] k, Int32 threshold = 256)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (k == null)
                throw new ArgumentNullException(nameof(k));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length is invalid");
            if (k.Length > arrayToBeQuantiled.Length)
                throw new ArgumentException("k array length cannot be greater than the array to be quantiled length");
            if (k.Length == 0) return new uint[0];
            int[] k_integers = new int[k.Length];
            for (int i = 0; i < k.Length; i++)
            {
                if (k[i] is < 0.0 or > 1.0)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");
                if (k[i] is < 0.0 or > 1.0)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0.0 and 1.0");
                if (i > 0 && k[i] < k[i - 1])
                    throw new ArgumentException("k array must be in ascending order");
                k_integers[i] = (int)Math.Round(k[i] * (arrayToBeQuantiled.Length - 1));
            }
            uint[] outputBuffer = new uint[arrayToBeQuantiled.Length];
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            SelectionAndPartitionRadixStableNotInPlaceMsdUIntInner_MSD(arrayToBeQuantiled, 0, arrayToBeQuantiled.Length, outputBuffer, shiftRightAmount, k_integers, 0, k_integers.Length, threshold);
            return outputBuffer;
        }
    }
}
