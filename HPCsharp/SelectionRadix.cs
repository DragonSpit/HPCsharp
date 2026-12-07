// Explanation and Reasoning:
// This file implements a set of Radix Selection algorithms using the Most Significant Digit (MSD) approach.
// It provides linear order for the Selection algorithm. In-place is possible because only one bin, while elements in other bins can be ignored or thrown away,
// which is not the case with sorting algorithms, where all bins are sorted.
//
// TODO: Improve the algorithm by doing the count for the next digit while moving elements into the bin that contains the k-th smallest element.
// TODO: Implement parallel version of the Radix Selection algorithm by pre-allocating counts for all array chunks to keep them around after parallel histogramming.
//       These will be used to determine how many elements are in each chunk that belong to the k-th bin. All chunks that have at least one
//       element that belongs to the k-th bin can then be processed in parallel to move those elements into the k-th bin. Starting index within
//       the k-th bin for each chunk can be determined by a prefix sum over the counts for each chunk.
// TODO: See if dual-count speeds up C# Histogram (counting), which is implemented in C++.
// TODO: Implement a version of k[] Selection which does not have all the elements in between k[]-th elements in their correct regions between the k[]-th elements.
//       This version will be faster since it does less work by moving elements only into the k[]-th bins.
// TODO: Implement a version of not-in-place k[]-th Radix Selection which is non-recursive.

using System;
using System.Collections.Generic;

namespace HPCsharp
{
    public static partial class Algorithm
    {
        // Move elements outside the k-th bin, the bin that k is in, which belong to the k-th bin, into the k-th bin.
        // Generic implementation that work for regions to the left or to the right of the k-th bin, and for any digit size.
        private static int MoveOutsideOfKthBinIn(uint[] a, int startOfOb, int lengthOfOb, int startOfKthBin, int lengthOfKthBin, int shiftRightAmount, uint bitMask, int kthBin)
        {
            int endOfKthBin = startOfKthBin + lengthOfKthBin - 1;
            int endOfOb = startOfOb + lengthOfOb - 1;
            int _current_ob = startOfOb, _current_ib = startOfKthBin; // _ob = outside of bin, _ib = inside of bin
            while (true)
            {
                // Look for the element that belongs in the bin that k is in, to move into that bin
                for (; _current_ob <= endOfOb; _current_ob++)
                    if (((a[_current_ob] >> shiftRightAmount) & bitMask) == kthBin) break;
                // Look for the first location in the bin that k is in, which has an element that does not belong in that bin
                if (_current_ob <= endOfOb)
                    for (; _current_ib <= endOfKthBin; _current_ib++)
                        if (((a[_current_ib] >> shiftRightAmount) & bitMask) != kthBin) break;

                if (_current_ob > endOfOb || _current_ib > endOfKthBin) break; // All the element outside the bin have been exhausted or the bin that k is in is full or 
                a[_current_ib++] = a[_current_ob++];    // Move the element that belongs in the bin into the bin
            }
            return _current_ib;
        }

        // Move elements to the left of the k-th bin, the bin that k is in, which belong to one of the k[] bins into their respective bins, ignoring the elements that do not belong to any of the k[] bins.
        // This function is not-in-place since the move step can overwrite elements that need to move to their destination k[] bin.
        // Lob = left of bin
        private static void MoveElementsLeftOfKthBinIntoBins(uint[] a, uint[] aOut, int startOfLob, int lengthOfLob, int[] startOfBin, HashSet<uint> kthBinsHashSet, int shiftRightAmount, uint bitMask)
        {
            int endOfLob = startOfLob + lengthOfLob - 1;
            // Search for the element that belongs in one of the bins that k[] are in, to move into the bin where it belongs
            for (int _currentLob = startOfLob; _currentLob <= endOfLob; _currentLob++)
            {
                uint digit = (a[_currentLob] >> shiftRightAmount) & bitMask;
                if (kthBinsHashSet.Contains(digit)) aOut[startOfBin[digit]++] = a[_currentLob];    // Move the Lob element that belongs in the bin into its bin
            }
        }

        // The rest of the elements within the current bin need to be examined to see if they belong to any of the k[] bins (including the current bin).
        // If an element does, then if it belongs to the current bin, then it's left in place, and if it belongs to one of the other k[] bins, then it needs to be moved into that bin.
        // At first don't worry about making it in-place, just move the elements that belong to the other k[] bins into their respective bins. Later in-place can be accomplished in a similar method as in-place MSD Radix Sort, but with fewer bins.
        private static void MoveElementsInsideKthBinIntoBins(uint[] a, uint[] aOut, int[] kthBins, int currentBin, int[] startOfBin, int lengthOfKthBin, HashSet<uint> kthBinsHashSet, int shiftRightAmount, uint bitMask)
        {
            for (int _currentIob = startOfBin[currentBin]; _currentIob < startOfBin[currentBin + 1]; _currentIob++) // Iob = inside of bin
            {
                uint digit = (a[_currentIob] >> shiftRightAmount) & bitMask;
                if (kthBinsHashSet.Contains(digit)) aOut[startOfBin[digit]++] = a[_currentIob]; // element belongs in one of the other k[] bins, so move it into that bin
            }
        }

        // Move elements outside the k-th bin, the bin that k is in, which belong to the k-th bin, into the k-th bin.
        // Generic implementation that work for regions to the left or to the right of the k-th bin, and for any digit size.
        private static int MoveOutsideOfKthBinInAndCount(uint[] a, int startOfOb, int lengthOfOb, int startOfKthBin, int lengthOfKthBin, int shiftRightAmount, uint bitMask, int kthBin, int[] count)
        {
            int endOfKthBin = startOfKthBin + lengthOfKthBin - 1;
            int endOfOb = startOfOb + lengthOfOb - 1;
            int _current_ob = startOfOb, _current_ib = startOfKthBin; // _ob = outside of bin, _ib = inside of bin
            int shiftRightAmountNextDigit = shiftRightAmount - Log2ofPowerOfTwoRadix;
            while (true)
            {
                // Look for the element that belongs in the bin that k is in, to move into that bin
                for (; _current_ob <= endOfOb; _current_ob++)
                    if (((a[_current_ob] >> shiftRightAmount) & bitMask) == kthBin) break;
                // Look for the first location in the bin that k is in, which has an element that does not belong in that bin
                if (_current_ob <= endOfOb)
                    for (; _current_ib <= endOfKthBin; _current_ib++)
                        if (((a[_current_ib] >> shiftRightAmount) & bitMask) != kthBin) break;
                        else count[(byte)(a[_current_ib] >> shiftRightAmountNextDigit)]++;

                if (_current_ob > endOfOb || _current_ib > endOfKthBin) break; // All the element outside the bin have been exhausted or the bin that k is in is full or 
                count[(byte)(a[_current_ob] >> shiftRightAmountNextDigit)]++;
                a[_current_ib++] = a[_current_ob++];    // Move the element that belongs in the bin into the bin
            }
            return _current_ib;
        }

        private static void RadixSelectiontInner(uint[] a, int first, int length, int shiftRightAmount, int k)
        {
            int last = first + length - 1;
            const uint bitMask = PowerOfTwoRadix - 1;

            var count = HPCsharp.Algorithm.HistogramOneByteComponent(a, first, last, shiftRightAmount);

            var startOfBin = new int[PowerOfTwoRadix + 1];
            startOfBin[0] = first; startOfBin[PowerOfTwoRadix] = last + 1;
            for (int i = 1; i < PowerOfTwoRadix; i++)
                startOfBin[i] = startOfBin[i - 1] + count[i - 1];

            // Determine which bin contains the k-th smallest element. kthBin will hold the bin number.
            int kthBin = 0, _current_ib;
            for (; kthBin < PowerOfTwoRadix; kthBin++)
            {
                int binLength = startOfBin[kthBin + 1] - startOfBin[kthBin];
                if (binLength == 0) continue; // skip empty bins
                if (k >= startOfBin[kthBin] && k <= (startOfBin[kthBin + 1] - 1)) break;
            }
            _current_ib = MoveOutsideOfKthBinIn(a, first, startOfBin[kthBin] - first, startOfBin[kthBin], startOfBin[kthBin + 1] - startOfBin[kthBin], shiftRightAmount, bitMask, kthBin);
            _current_ib = MoveOutsideOfKthBinIn(a, startOfBin[kthBin + 1], last - startOfBin[kthBin + 1] + 1, _current_ib, startOfBin[kthBin + 1] - _current_ib, shiftRightAmount, bitMask, kthBin);

            if (shiftRightAmount > 0)          // end recursion when all the bits have been processes
            {
                if (shiftRightAmount >= Log2ofPowerOfTwoRadix) shiftRightAmount -= Log2ofPowerOfTwoRadix;
                else shiftRightAmount = 0;
                // Only recurse into the bin that contains the k-th smallest element and if more than one element is in that bin
                if ((startOfBin[kthBin + 1] - startOfBin[kthBin]) > 1)
                    RadixSelectiontInner(a, startOfBin[kthBin], startOfBin[kthBin + 1] - startOfBin[kthBin], shiftRightAmount, k);
                else if ((startOfBin[kthBin + 1] - startOfBin[kthBin]) == 1) return; // Only one element in the bin that k is in, so it must be the k-th smallest element
                else throw new Exception("RadixSelectiontMsdInner: No elements in the bin that k is in, which should never happen");
            }
        }

        private static void RadixSelectiontNonRecursiveInner(uint[] a, int first, int length, int shiftRightAmount, int k)
        {
            int last = first + length - 1;
            const uint bitMask = PowerOfTwoRadix - 1;

            while (shiftRightAmount >= 0)
            {
                var count = HPCsharp.Algorithm.HistogramOneByteComponent(a, first, last, shiftRightAmount);

                var startOfBin = new int[PowerOfTwoRadix + 1];
                startOfBin[0] = first; startOfBin[PowerOfTwoRadix] = last + 1;
                for (int i = 1; i < PowerOfTwoRadix; i++)
                    startOfBin[i] = startOfBin[i - 1] + count[i - 1];

                // Determine which bin contains the k-th smallest element. kthBin will hold the bin number.
                int kthBin = 0, _current_ib;
                for (; kthBin < PowerOfTwoRadix; kthBin++)
                {
                    int binLength = startOfBin[kthBin + 1] - startOfBin[kthBin];
                    if (binLength == 0) continue; // skip empty bins
                    if (k >= startOfBin[kthBin] && k <= (startOfBin[kthBin + 1] - 1)) break;
                }
                _current_ib = MoveOutsideOfKthBinIn(a, first, startOfBin[kthBin] - first, startOfBin[kthBin], startOfBin[kthBin + 1] - startOfBin[kthBin], shiftRightAmount, bitMask, kthBin);
                _current_ib = MoveOutsideOfKthBinIn(a, startOfBin[kthBin + 1], last - startOfBin[kthBin + 1] + 1, _current_ib, startOfBin[kthBin + 1] - _current_ib, shiftRightAmount, bitMask, kthBin);

                if (shiftRightAmount == 0) break;
                if (shiftRightAmount >= Log2ofPowerOfTwoRadix) shiftRightAmount -= Log2ofPowerOfTwoRadix;
                else shiftRightAmount = 0;
                // Only recurse into the bin that contains the k-th smallest element and if more than one element is in that bin
                if ((startOfBin[kthBin + 1] - startOfBin[kthBin]) > 1)
                {
                    first = startOfBin[kthBin];
                    length = startOfBin[kthBin + 1] - startOfBin[kthBin];
                    last = first + length - 1;
                }
                else if ((startOfBin[kthBin + 1] - startOfBin[kthBin]) == 1) return; // Only one element in the bin that k is in, so it must be the k-th smallest element
                else throw new Exception("RadixSelectiontMsdInner: No elements in the bin that k is in, which should never happen");
            }
        }

        private static void RadixSelectiontNonRecursiveInner2(uint[] a, int first, int length, int shiftRightAmount, int k)
        {
            int last = first + length - 1;
            const uint bitMask = PowerOfTwoRadix - 1;

            var count = HPCsharp.Algorithm.HistogramOneByteComponentConstantOptimized(a, first, last, shiftRightAmount);

            while (shiftRightAmount >= 0)
            {
                var startOfBin = new int[PowerOfTwoRadix + 1];
                startOfBin[0] = first; startOfBin[PowerOfTwoRadix] = last + 1;
                for (int i = 1; i < PowerOfTwoRadix; i++)
                    startOfBin[i] = startOfBin[i - 1] + count[i - 1];
                for (int i = 0; i < PowerOfTwoRadix; i++)
                    count[i] = 0;

                // Determine which bin contains the k-th smallest element. kthBin will hold the bin number.
                int kthBin = 0, _current_ib;
                for (; kthBin < PowerOfTwoRadix; kthBin++)
                {
                    int binLength = startOfBin[kthBin + 1] - startOfBin[kthBin];
                    if (binLength == 0) continue; // skip empty bins
                    if (k >= startOfBin[kthBin] && k <= (startOfBin[kthBin + 1] - 1)) break;
                }
                _current_ib = MoveOutsideOfKthBinInAndCount(a, first, startOfBin[kthBin] - first, startOfBin[kthBin], startOfBin[kthBin + 1] - startOfBin[kthBin], shiftRightAmount, bitMask, kthBin, count);
                _current_ib = MoveOutsideOfKthBinInAndCount(a, startOfBin[kthBin + 1], last - startOfBin[kthBin + 1] + 1, _current_ib, startOfBin[kthBin + 1] - _current_ib, shiftRightAmount, bitMask, kthBin, count);

                int shiftRightAmountNextDigit = shiftRightAmount - Log2ofPowerOfTwoRadix;
                for (; _current_ib < startOfBin[kthBin + 1]; _current_ib++)
                    count[(byte)(a[_current_ib] >> shiftRightAmountNextDigit)]++;

                if (shiftRightAmount == 0) break;
                if (shiftRightAmount >= Log2ofPowerOfTwoRadix) shiftRightAmount -= Log2ofPowerOfTwoRadix;
                else shiftRightAmount = 0;
                // Only process the bin that contains the k-th smallest element and if more than one element is in that bin
                if ((startOfBin[kthBin + 1] - startOfBin[kthBin]) > 1)
                {
                    first = startOfBin[kthBin];
                    length = startOfBin[kthBin + 1] - startOfBin[kthBin];
                    last = first + length - 1;
                }
                else if ((startOfBin[kthBin + 1] - startOfBin[kthBin]) == 1) return; // Only one element in the bin that k is in, so it must be the k-th smallest element
                else throw new Exception("RadixSelectiontMsdInner: No elements in the bin that k is in, which should never happen");
            }
        }

        /// <summary>
        /// In-place Radix Selection of the k-th element in an array. Processes one byte-digits at a time.
        /// </summary>
        /// <param name="arrayToBeSelected">array that is to be selected from in place</param>
        /// <param name="start">starting index of the subarray</param>
        /// <param name="length">length of the subarray</param>
        /// <param name="k">index of the desired element to be selected</param>
        public static uint SelectRadix(this uint[] arrayToBeSelected, Int32 start, Int32 length, Int32 k)
        {
            if (arrayToBeSelected == null)
                throw new ArgumentNullException(nameof(arrayToBeSelected));
            if (start < 0 || length <= 0)
                throw new ArgumentOutOfRangeException(nameof(k), "l or r are invalid");
            if (k < start || k > (start + arrayToBeSelected.Length))
                throw new ArgumentOutOfRangeException(nameof(k), "k must be between start and (start + length)");
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            RadixSelectiontNonRecursiveInner2(arrayToBeSelected, start, length, shiftRightAmount, k);
            return arrayToBeSelected[k];
        }
        /// <summary>
        /// In-place Radix Selection of the k-th element in an array. Processes one byte-digits at a time.
        /// </summary>
        /// <param name="arrayToBeSelected">array that is to be sorted in place</param>
        /// <param name="k">index of the desired element to be selected</param>
        public static uint SelectRadix(this uint[] arrayToBeSelected, Int32 k)
        {
            if (arrayToBeSelected == null)
                throw new ArgumentNullException(nameof(arrayToBeSelected));
            if (arrayToBeSelected.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeSelected.Length), "array length is invalid");
            if (k < 0 || k > arrayToBeSelected.Length)
                throw new ArgumentOutOfRangeException(nameof(k), "k must be between start and (start + length)");
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            RadixSelectiontNonRecursiveInner2(arrayToBeSelected, 0, arrayToBeSelected.Length, shiftRightAmount, k);
            return arrayToBeSelected[k];
        }

        // Process 16-bit digits at a time, since the count array fits in modern CPU cache.
        private static void RadixSelectionWordInner(uint[] a, int first, int length, int shiftRightAmount, int k)
        {
            int last = first + length - 1;
            const int PowerOfTwoRadix_loc = 256 * 256;
            const int Log2ofPowerOfTwoRadix_loc = 16;
            const uint bitMask = PowerOfTwoRadix_loc - 1;

            var count = HPCsharp.Algorithm.HistogramOneWordComponent(a, first, last, shiftRightAmount);

            var startOfBin = new int[PowerOfTwoRadix_loc + 1];
            startOfBin[0] = first; startOfBin[PowerOfTwoRadix_loc] = last + 1;
            for (int i = 1; i < PowerOfTwoRadix_loc; i++)
                startOfBin[i] = startOfBin[i - 1] + count[i - 1];

            // Determine which bin contains the k-th smallest element. kthBin will hold the bin number.
            int kthBin, _current_ib;
            for (kthBin = 0; kthBin < PowerOfTwoRadix_loc; kthBin++)
            {
                int binLength = startOfBin[kthBin + 1] - startOfBin[kthBin];
                if (binLength == 0) continue; // skip empty bins
                if (k >= startOfBin[kthBin] && k <= (startOfBin[kthBin + 1] - 1)) break;
            }
            _current_ib = MoveOutsideOfKthBinIn(a, first, startOfBin[kthBin] - first, startOfBin[kthBin], startOfBin[kthBin + 1] - startOfBin[kthBin], shiftRightAmount, bitMask, kthBin);
            _current_ib = MoveOutsideOfKthBinIn(a, startOfBin[kthBin + 1], last - startOfBin[kthBin + 1] + 1, _current_ib, startOfBin[kthBin + 1] - _current_ib, shiftRightAmount, bitMask, kthBin);

            if (shiftRightAmount > 0)          // end recursion when all the bits have been processes
            {
                if (shiftRightAmount >= Log2ofPowerOfTwoRadix_loc) shiftRightAmount -= Log2ofPowerOfTwoRadix_loc;
                else shiftRightAmount = 0;
                // Only recurse into the bin that contains the k-th smallest element and if more than one element is in that bin
                if ((startOfBin[kthBin + 1] - startOfBin[kthBin]) > 1)
                    RadixSelectionWordInner(a, startOfBin[kthBin], startOfBin[kthBin + 1] - startOfBin[kthBin], shiftRightAmount, k);
                else if ((startOfBin[kthBin + 1] - startOfBin[kthBin]) == 1) return; // Only one element in the bin that k is in, so it must be the k-th smallest element
                else throw new Exception("RadixSelectiontMsdInner: No elements in the bin that k is in, which should never happen");
            }
        }
        /// <summary>
        /// In-place Radix Selection of the k-th element in an array. Processes one word-digit (16-bits) at a time.
        /// </summary>
        /// <param name="arrayToBeSelected">array that is to be selected from in place</param>
        /// <param name="start">starting index of the subarray</param>
        /// <param name="length">length of the subarray</param>
        /// <param name="k">index of the desired element to be selected</param>
        public static uint SelectRadixWord(this uint[] arrayToBeSelected, Int32 start, Int32 length, Int32 k)
        {
            if (arrayToBeSelected == null)
                throw new ArgumentNullException(nameof(arrayToBeSelected));
            if (start < 0 || length <= 0)
                throw new ArgumentOutOfRangeException(nameof(k), "l or r are invalid");
            if (k < start || k > (start + arrayToBeSelected.Length))
                throw new ArgumentOutOfRangeException(nameof(k), "k must be between start and (start + length)");
            const int Log2ofPowerOfTwoRadix_loc = 16;
            int shiftRightAmount = (sizeof(uint) / 2 * 16) - Log2ofPowerOfTwoRadix_loc;
            RadixSelectionWordInner(arrayToBeSelected, start, length, shiftRightAmount, k);
            return arrayToBeSelected[k];
        }
        /// <summary>
        /// In-place Radix Selection of the k-th element in an array. Processes one word-digit (16-bits) at a time.
        /// </summary>
        /// <param name="arrayToBeSelected">array that is to be selected from in place</param>
        /// <param name="k">index of the desired element to be selected</param>
        public static uint SelectRadixWord(this uint[] arrayToBeSelected, Int32 k)
        {
            if (arrayToBeSelected == null)
                throw new ArgumentNullException(nameof(arrayToBeSelected));
            if (arrayToBeSelected.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeSelected.Length), "array length is invalid");
            if (k < 0 || k > arrayToBeSelected.Length)
                throw new ArgumentOutOfRangeException(nameof(k), "k must be between start and (start + length)");
            const int Log2ofPowerOfTwoRadix_loc = 16;
            int shiftRightAmount = (sizeof(uint) / 2 * 16) - Log2ofPowerOfTwoRadix_loc;
            RadixSelectionWordInner(arrayToBeSelected, 0, arrayToBeSelected.Length, shiftRightAmount, k);
            return arrayToBeSelected[k];
        }

        // Move elements outside the k-th bin, the bin that k is in, into the k-th bin
        // For not-in-place version.
        private static void MoveOutsideOfKthBinIn_NotInPlace(uint[] a_in, uint[] b_out, int startOfOb, int lengthOfOb, int startWithinKthBin,
                                                            int shiftRightAmount, uint bitMask, int kthBin)
        {
            int endOfOb = startOfOb + lengthOfOb - 1;  // end of outside of bin is inclusive
            for (; startOfOb <= endOfOb; startOfOb++)
            {
                if (((a_in[startOfOb] >> shiftRightAmount) & bitMask) == kthBin)
                    b_out[startWithinKthBin++] = a_in[startOfOb];    // Move the element that belongs in the k-th bin into the k-th bin
            }
        }

        // Sequential not-in-place version.
        private static void RadixSelectionInner2(uint[] a, uint[] b, int first, int length, int shiftRightAmount, int digit, int k)
        {
            int last = first + length - 1;
            const uint bitMask = PowerOfTwoRadix - 1;

            var count = HistogramOneByteComponent(a, first, last, shiftRightAmount);
            var startOfBin = new int[PowerOfTwoRadix + 1];
            startOfBin[0] = first; startOfBin[PowerOfTwoRadix] = last + 1;
            for (int i = 1; i < PowerOfTwoRadix; i++)
                startOfBin[i] = startOfBin[i - 1] + count[i - 1];

            // Determine which bin contains the k-th smallest element. kthBin will hold the bin number.
            int kthBin = 0;
            for (; kthBin < PowerOfTwoRadix; kthBin++)
                if (k >= startOfBin[kthBin] && k <= (startOfBin[kthBin + 1] - 1)) break;

            MoveOutsideOfKthBinIn_NotInPlace(a, b, first, length, startOfBin[kthBin], shiftRightAmount, bitMask, kthBin);

            if (shiftRightAmount > 0)          // end recursion when all the bits have been processes
            {
                if (shiftRightAmount >= Log2ofPowerOfTwoRadix) shiftRightAmount -= Log2ofPowerOfTwoRadix;
                else shiftRightAmount = 0;
                digit--;
                if (digit < 0) return;
                // Only recurse into the bin that contains the k-th smallest element and if more than one element is in that bin
                if ((startOfBin[kthBin + 1] - startOfBin[kthBin]) > 1)
                    RadixSelectionInner2(b, a, startOfBin[kthBin], startOfBin[kthBin + 1] - startOfBin[kthBin], shiftRightAmount, digit, k);
                else if ((startOfBin[kthBin + 1] - startOfBin[kthBin]) == 1)
                {
                    if (Int32.IsOddInteger(digit)) return; // Only one element in the bin that k is in, so it must be the k-th smallest element
                    else { a[startOfBin[kthBin]] = b[startOfBin[kthBin]]; return; }
                }
                else throw new Exception("RadixSelectiontInner2: No elements in the bin that k is in, which should never happen");
            }
        }
        // Sequential not-in-place version, non-recursive implementation.
        private static void RadixSelectionInnerNonRecursive(uint[] a, uint[] b, int first, int length, int k)
        {
            const uint bitMask = PowerOfTwoRadix - 1;
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            int digit = sizeof(int) - 1;
            var startOfBin = new int[PowerOfTwoRadix + 1];

            while (digit >= 0)
            {
                int last = first + length - 1;
                var count = HistogramOneByteComponent(a, first, last, shiftRightAmount);
                startOfBin[0] = first; startOfBin[PowerOfTwoRadix] = last + 1;
                for (int i = 1; i < PowerOfTwoRadix; i++)
                    startOfBin[i] = startOfBin[i - 1] + count[i - 1];

                // Determine which bin contains the k-th smallest element. kthBin will hold the bin number.
                int kthBin = 0;
                for (; kthBin < PowerOfTwoRadix; kthBin++)
                    if (k >= startOfBin[kthBin] && k <= (startOfBin[kthBin + 1] - 1)) break;

                MoveOutsideOfKthBinIn_NotInPlace(a, b, first, length, startOfBin[kthBin], shiftRightAmount, bitMask, kthBin);

                if (shiftRightAmount <= 0) break;
                digit--;
                if ((startOfBin[kthBin + 1] - startOfBin[kthBin]) > 1)
                {
                    first = startOfBin[kthBin];
                    length = startOfBin[kthBin + 1] - startOfBin[kthBin];
                    (a, b) = (b, a); // swap a and b for next iteration
                    if (shiftRightAmount >= Log2ofPowerOfTwoRadix) shiftRightAmount -= Log2ofPowerOfTwoRadix;
                    else shiftRightAmount = 0;
                }
                else if ((startOfBin[kthBin + 1] - startOfBin[kthBin]) == 1)
                {
                    if (Int32.IsOddInteger(digit)) break; // Only one element in the bin that k is in, so it must be the k-th smallest element
                    else { a[startOfBin[kthBin]] = b[startOfBin[kthBin]]; break; }
                }
                else throw new Exception("RadixSelectiontInner2: No elements in the bin that k is in, which should never happen");
            }
        }
        /// <summary>
        /// Not-In-place Radix Selection, non-recursive implementation.
        /// </summary>
        /// <param name="arrayToBeSelected">array that is to be selected from in place</param>
        /// <param name="start">starting index of the subarray</param>
        /// <param name="length">length of the subarray</param>
        /// <param name="k">index of the desired element to be selected</param>
        /// <returns>the k-th smallest element in the array</returns>
        public static uint SelectRadixNotInPlace(this uint[] arrayToBeSelected, Int32 start, Int32 length, Int32 k)
        {
            if (arrayToBeSelected == null)
                throw new ArgumentNullException(nameof(arrayToBeSelected));
            if (start < 0 || length <= 0)
                throw new ArgumentOutOfRangeException(nameof(k), "l or r are invalid");
            if (k < start || k > (start + arrayToBeSelected.Length))
                throw new ArgumentOutOfRangeException(nameof(k), "k must be between start and (start + length)");
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            int digit = sizeof(int) - 1;
            uint[] tmpArray = new uint[arrayToBeSelected.Length];
            //RadixSelectionInner2(arrayToBeSelected, tmpArray, start, length, shiftRightAmount, digit, k);
            RadixSelectionInnerNonRecursive(arrayToBeSelected, tmpArray, start, length, k);
            return arrayToBeSelected[k];
        }
        /// <summary>
        /// Not-In-place Radix Selection, non-recursive implementation.
        /// </summary>
        /// <param name="arrayToBeSelected">array that is to be sorted in place</param>
        /// <param name="k">index of the desired element to be selected</param>
        /// <returns>the k-th smallest element in the array</returns>
        public static uint SelectRadixNotInPlace(this uint[] arrayToBeSelected, Int32 k)
        {
            if (arrayToBeSelected == null)
                throw new ArgumentNullException(nameof(arrayToBeSelected));
            if (arrayToBeSelected.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeSelected.Length), "array length is invalid");
            if (k < 0 || k > arrayToBeSelected.Length)
                throw new ArgumentOutOfRangeException(nameof(k), "k must be between start and (start + length)");
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            int digit = sizeof(int) - 1;
            uint[] tmpArray = new uint[arrayToBeSelected.Length];
            //RadixSelectionInner2(arrayToBeSelected, tmpArray, 0, arrayToBeSelected.Length, shiftRightAmount, digit, k);
            RadixSelectionInnerNonRecursive(arrayToBeSelected, tmpArray, 0, arrayToBeSelected.Length, k);
            return arrayToBeSelected[k];
        }

        /// <summary>
        /// In-place Radix Selection of the k[]-th elements in an array. Not a stable algorithm.
        /// </summary>
        /// <param name="arrayToBeSelected">array that is to be selected in place</param>
        /// <param name="start">starting index of the subarray</param>
        /// <param name="length">length of the subarray</param>
        /// <param name="k">array of indexes of the desired elements to be selected in ascending order</param>
        /// <param name="threshold">for array size smaller than threshold Array.Sort will be used instead of MSD Radix Sort like algorithm</param>
        /// <returns>array of the k[]-th elements in ascending order</returns>
        public static uint[] SelectRadix(this uint[] arrayToBeSelected, Int32 start, Int32 length, Int32[] k, Int32 threshold = 1024)
        {
            if (arrayToBeSelected == null)
                throw new ArgumentNullException(nameof(arrayToBeSelected));
            if (k == null)
                throw new ArgumentNullException(nameof(k));
            if (arrayToBeSelected.Length <= 0 || length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeSelected.Length), "array length or length is invalid");
            if (k.Length > arrayToBeSelected.Length)
                throw new ArgumentException("k array length cannot be greater than the array to be selected length");
            if (k.Length == 0) return Array.Empty<uint>();
            for (int i = 0; i < k.Length; i++)
            {
                if (k[i] < 0 || k[i] >= arrayToBeSelected.Length)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0 and array length - 1");
                if (i > 0 && k[i] < k[i - 1])
                    throw new ArgumentException("k array must be in ascending order");
            }
            int shiftRightAmount = sizeof(uint) * 8 - Log2ofPowerOfTwoRadix;
            // Insertion Sort or Heap Sort could be passed in as another base case since they are both in-place
            QuantileAndPartitionRadixMsdUIntInner(arrayToBeSelected, start, length, shiftRightAmount, k, 0, k.Length, Array.Sort, threshold);
            uint[] result = new uint[k.Length];
            for (int i = 0; i < k.Length; i++)
                result[i] = arrayToBeSelected[k[i]];
            return result;
        }
        /// <summary>
        /// In-place Radix Selection of the k[]-th elements in an array. Not a stable algorithm.
        /// </summary>
        /// <param name="arrayToBeSelected">array that is to be selected from in place</param>
        /// <param name="k">array of indexes of the desired elements to be selected in ascending order</param>
        /// <param name="threshold">for array size smaller than threshold Array.Sort will be used instead of MSD Radix Sort like algorithm</param>
        /// <returns>array of the k[]-th elements in ascending order</returns>
        public static uint[] SelectRadix(this uint[] arrayToBeSelected, Int32[] k, Int32 threshold = 1024)
        {
            if (arrayToBeSelected == null)
                throw new ArgumentNullException(nameof(arrayToBeSelected));
            if (k == null)
                throw new ArgumentNullException(nameof(k));
            if (arrayToBeSelected.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeSelected.Length), "array length is invalid");
            if (k.Length > arrayToBeSelected.Length)
                throw new ArgumentException("k array length cannot be greater than the array to be selected length");
            if (k.Length == 0) return Array.Empty<uint>();
            for (int i = 0; i < k.Length; i++)
            {
                if (k[i] < 0 || k[i] >= arrayToBeSelected.Length)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0 and array length - 1");
                if (i > 0 && k[i] < k[i - 1])
                    throw new ArgumentException("k array must be in ascending order");
            }
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            QuantileAndPartitionRadixMsdUIntInner(arrayToBeSelected, 0, arrayToBeSelected.Length, shiftRightAmount, k, 0, k.Length, Array.Sort, threshold);
            uint[] result = new uint[k.Length];
            for (int i = 0; i < k.Length; i++)
                result[i] = arrayToBeSelected[k[i]];
            return result;
        }

        /// <summary>
        /// In-place Radix Selection of the k[]-th elements in an array. Not a stable algorithm.
        /// </summary>
        /// <param name="arrayToBeSelected">array that is to be selected in place</param>
        /// <param name="start">starting index of the subarray</param>
        /// <param name="length">length of the subarray</param>
        /// <param name="k">array of indexes of the desired elements to be selected in ascending order</param>
        /// <param name="threshold">for array size smaller than threshold Array.Sort will be used instead of MSD Radix Sort like algorithm</param>
        /// <returns>array of the k[]-th elements in ascending order</returns>
        public static ulong[] SelectRadix(this ulong[] arrayToBeSelected, Int32 start, Int32 length, Int32[] k, Int32 threshold = 1024)
        {
            if (arrayToBeSelected == null)
                throw new ArgumentNullException(nameof(arrayToBeSelected));
            if (k == null)
                throw new ArgumentNullException(nameof(k));
            if (arrayToBeSelected.Length <= 0 || length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeSelected.Length), "array length or length is invalid");
            if (k.Length > arrayToBeSelected.Length)
                throw new ArgumentException("k array length cannot be greater than the array to be selected length");
            if (k.Length == 0) return Array.Empty<ulong>();
            for (int i = 0; i < k.Length; i++)
            {
                if (k[i] < 0 || k[i] >= arrayToBeSelected.Length)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0 and array length - 1");
                if (i > 0 && k[i] < k[i - 1])
                    throw new ArgumentException("k array must be in ascending order");
            }
            int shiftRightAmount = (sizeof(ulong) * 8) - Log2ofPowerOfTwoRadix;
            // Insertion Sort or Heap Sort could be passed in as another base case since they are both in-place
            QuantileAndPartitionRadixMsdUIntInner(arrayToBeSelected, start, length, shiftRightAmount, k, 0, k.Length, Array.Sort, threshold);
            ulong[] result = new ulong[k.Length];
            for (int i = 0; i < k.Length; i++)
                result[i] = arrayToBeSelected[k[i]];
            return result;
        }
        /// <summary>
        /// In-place Radix Selection of the k[]-th elements in an array. Not a stable algorithm.
        /// </summary>
        /// <param name="arrayToBeSelected">array that is to be selected from in place</param>
        /// <param name="k">array of indexes of the desired elements to be selected in ascending order</param>
        /// <param name="threshold">for array size smaller than threshold Array.Sort will be used instead of MSD Radix Sort like algorithm</param>
        /// <returns>array of the k[]-th elements in ascending order</returns>
        public static ulong[] SelectRadix(this ulong[] arrayToBeSelected, Int32[] k, Int32 threshold = 1024)
        {
            if (arrayToBeSelected == null)
                throw new ArgumentNullException(nameof(arrayToBeSelected));
            if (k == null)
                throw new ArgumentNullException(nameof(k));
            if (arrayToBeSelected.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeSelected.Length), "array length is invalid");
            if (k.Length > arrayToBeSelected.Length)
                throw new ArgumentException("k array length cannot be greater than the array to be selected length");
            if (k.Length == 0) return Array.Empty<ulong>();
            for (int i = 0; i < k.Length; i++)
            {
                if (k[i] < 0 || k[i] >= arrayToBeSelected.Length)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0 and array length - 1");
                if (i > 0 && k[i] < k[i - 1])
                    throw new ArgumentException("k array must be in ascending order");
            }
            int shiftRightAmount = (sizeof(ulong) * 8) - Log2ofPowerOfTwoRadix;
            QuantileAndPartitionRadixMsdUIntInner(arrayToBeSelected, 0, arrayToBeSelected.Length, shiftRightAmount, k, 0, k.Length, Array.Sort, threshold);
            ulong[] result = new ulong[k.Length];
            for (int i = 0; i < k.Length; i++)
                result[i] = arrayToBeSelected[k[i]];
            return result;
        }

        // outputInTmpArray is sampled at the time of the call to this function.
        internal static void SelectionRadixStableNotInPlaceMsdUIntInner(uint[] input_array, int first, int length, uint[] tmp_array, int shiftRightAmount, bool outputInTmpArray, Int32[] k, int kStart, int kLength, int threshold = 256)
        {
            if (length < threshold)
            {
                SortMerge(input_array, first, length, tmp_array);
                if (!outputInTmpArray)
                    Array.Copy(tmp_array, first, input_array, first, length);
                return;
            }
            int last = first + length - 1;
            const uint bitMask = PowerOfTwoRadix - 1;

            var count = HistogramOneByteComponent(input_array, first, last, shiftRightAmount);

            var startOfBin = new int[PowerOfTwoRadix + 1];
            var endOfBin = new int[PowerOfTwoRadix];
            startOfBin[0] = endOfBin[0] = first; startOfBin[PowerOfTwoRadix] = -1;         // sentinel
            for (int i = 1; i < PowerOfTwoRadix; i++)
                startOfBin[i] = endOfBin[i] = startOfBin[i - 1] + count[i - 1];
            //writeDebug.WriteLine("first = {0}   last = {1}   shiftRightAmount = {2}", first, last, shiftRightAmount);
            //for (int i = 0; i < PowerOfTwoRadix; i++)
            //    writeDebug.WriteLine("count[{0}] = {1}", i, startOfBin[i]);

            for (int current = first; current <= last; current++)
            {
                tmp_array[endOfBin[(input_array[current] >> shiftRightAmount) & bitMask]++] = input_array[current];
                //Console.WriteLine("curr: {0}, index: {1}, startOfBin: {2}", current, (input_array[current] >> shiftRightAmount) & bitMask, startOfBin[(input_array[current] >> shiftRightAmount) & bitMask]);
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
                        SelectionRadixStableNotInPlaceMsdUIntInner(tmp_array, startOfBin[bin], endOfBin[bin] - startOfBin[bin], input_array, shiftRightAmount, !outputInTmpArray, k, kNewStart, kNewLength);
                    }
                }
            }
        }
        /// <summary>
        /// Not-in-place Selection single value. k = 0 means the minimum value, k = arrayToBeQuantiled.Length - 1 means the maximum value, and k = arrayToBeQuantiled.Length / 2 means the median value.
        /// Not a stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be selected not in place</param>
        /// <param name="k">index of the desired element to be selected</param>
        /// <param name="threshold">for array size smaller than threshold Merge Sort will be used instead</param>
        public static void SelectionRadixNotInPlace(this uint[] arrayToBeQuantiled, int k, int threshold = 256)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length is invalid");
            if (k < 0 || k >= arrayToBeQuantiled.Length)
                throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0 and the array length minus 1");

            uint[] workBuffer = new uint[arrayToBeQuantiled.Length];
            int[] kArray = new int[1] { k };
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            SelectionRadixStableNotInPlaceMsdUIntInner(arrayToBeQuantiled, 0, arrayToBeQuantiled.Length, workBuffer, shiftRightAmount, false, kArray, 0, kArray.Length, threshold);
        }
        /// <summary>
        /// Not-in-place Selection with an array of indexes.
        /// A stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be selected not in place</param>
        /// <param name="k">array of indexes of the desired elements to be selected by, in ascending order</param>
        /// <param name="threshold">for array size smaller than threshold Merge Sort will be used instead</param>
        public static void SelectionRadixNotInPlace(this uint[] arrayToBeQuantiled, int[] k, Int32 threshold = 256)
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
            for (int i = 0; i < k.Length; i++)
            {
                if (k[i] < 0 || k[i] >= arrayToBeQuantiled.Length)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0 and the array length minus 1");
                if (i > 0 && k[i] < k[i - 1])
                    throw new ArgumentException("k array must be in ascending order");
            }
            uint[] workBuffer = new uint[arrayToBeQuantiled.Length];
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            SelectionRadixStableNotInPlaceMsdUIntInner(arrayToBeQuantiled, 0, arrayToBeQuantiled.Length, workBuffer, shiftRightAmount, false, k, 0, k.Length, threshold);
        }

        // outputInTmpArray is sampled at the time of the call to this function.
        // Only the most significant digit is processed by this function, since permutation will copy all elements into the output_array.
        private static void SelectionAndPartitionRadixStableNotInPlaceMsdUIntInner_NotMSD(uint[] input_array, int first, int length, uint[] output_array, int shiftRightAmount, Int32[] k, int kStart, int kLength, int threshold = 256)
        {
            if (length < threshold)
            {
                SortMerge(input_array, first, length, output_array);
                Array.Copy(output_array, first, input_array, first, length);
                return;
            }
            int last = first + length - 1;
            const uint bitMask = PowerOfTwoRadix - 1;

            var count = HistogramOneByteComponent(input_array, first, last, shiftRightAmount);

            var startOfBin = new int[PowerOfTwoRadix + 1];
            var endOfBin = new int[PowerOfTwoRadix];
            startOfBin[0] = endOfBin[0] = first; startOfBin[PowerOfTwoRadix] = -1;         // sentinel
            for (int i = 1; i < PowerOfTwoRadix; i++)
                startOfBin[i] = endOfBin[i] = startOfBin[i - 1] + count[i - 1];

            for (int current = first; current <= last; current++)   // Permute
            {
                output_array[endOfBin[(input_array[current] >> shiftRightAmount) & bitMask]++] = input_array[current];
            }
            Array.Copy(output_array, first, input_array, first, length);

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
                        SelectionAndPartitionRadixStableNotInPlaceMsdUIntInner_NotMSD(input_array, startOfBin[bin], endOfBin[bin] - startOfBin[bin], output_array, shiftRightAmount, k, kNewStart, kNewLength);  // output stays in the output_array for the rest of the recursion
                    }
                }
            }
        }
        // outputInTmpArray is sampled at the time of the call to this function.
        // Only the most significant digit is processed by this function, since permutation will copy all elements into the output_array.
        internal static void SelectionAndPartitionRadixStableNotInPlaceMsdUIntInner_MSD(uint[] input_array, int first, int length, uint[] output_array, int shiftRightAmount, Int32[] k, int kStart, int kLength, int threshold = 256)
        {
            if (length < threshold)
            {
                SortMerge(input_array, first, length, output_array);
                return;
            }
            int last = first + length - 1;
            const uint bitMask = PowerOfTwoRadix - 1;

            var count = HistogramOneByteComponent(input_array, first, last, shiftRightAmount);

            var startOfBin = new int[PowerOfTwoRadix + 1];
            var endOfBin = new int[PowerOfTwoRadix];
            startOfBin[0] = endOfBin[0] = first; startOfBin[PowerOfTwoRadix] = -1;         // sentinel
            for (int i = 1; i < PowerOfTwoRadix; i++)
                startOfBin[i] = endOfBin[i] = startOfBin[i - 1] + count[i - 1];

            for (int current = first; current <= last; current++)   // Permute
            {
                output_array[endOfBin[(input_array[current] >> shiftRightAmount) & bitMask]++] = input_array[current];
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
                        SelectionAndPartitionRadixStableNotInPlaceMsdUIntInner_NotMSD(output_array, startOfBin[bin], endOfBin[bin] - startOfBin[bin], input_array, shiftRightAmount, k, kNewStart, kNewLength);  // output stays in the output_array for the rest of the recursion
                    }
                }
            }
        }
        /// <summary>
        /// Not-in-place Selection and Partition single value. k = 0 means the minimum value, k = arrayToBeQuantiled.Length - 1 means the maximum value, and k = arrayToBeQuantiled.Length / 2 means the median value.
        /// Not a stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be selected and partitioned not in place</param>
        /// <param name="k">index of the desired element to be selected</param>
        /// <param name="threshold">for array size smaller than threshold Merge Sort will be used instead</param>
        public static void SelectionAndPartitionRadixNotInPlace(this uint[] arrayToBeQuantiled, int k, int threshold = 256)
        {
            if (arrayToBeQuantiled == null)
                throw new ArgumentNullException(nameof(arrayToBeQuantiled));
            if (arrayToBeQuantiled.Length <= 0)
                throw new ArgumentOutOfRangeException(nameof(arrayToBeQuantiled.Length), "array length is invalid");
            if (k < 0 || k >= arrayToBeQuantiled.Length)
                throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0 and the array length minus 1");

            uint[] workBuffer = new uint[arrayToBeQuantiled.Length];
            int[] kArray = new int[1] { k };
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            SelectionAndPartitionRadixStableNotInPlaceMsdUIntInner_MSD(arrayToBeQuantiled, 0, arrayToBeQuantiled.Length, workBuffer, shiftRightAmount, kArray, 0, kArray.Length, threshold);
        }
        /// <summary>
        /// Not-in-place Selection and Partition with an array of indexes.
        /// A stable algorithm. Uses Radix-style algorithm.
        /// </summary>
        /// <param name="arrayToBeQuantiled">array that is to be selected and partitioned not in place</param>
        /// <param name="k">array of indexes of the desired elements to be selected by, in ascending order</param>
        /// <param name="threshold">for array size smaller than threshold Merge Sort will be used instead</param>
        public static void SelectionAndPartitionRadixNotInPlace(this uint[] arrayToBeQuantiled, int[] k, Int32 threshold = 256)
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
            for (int i = 0; i < k.Length; i++)
            {
                if (k[i] < 0 || k[i] >= arrayToBeQuantiled.Length)
                    throw new ArgumentOutOfRangeException(nameof(k), "k is out of bounds. k must be between 0 and the array length minus 1");
                if (i > 0 && k[i] < k[i - 1])
                    throw new ArgumentException("k array must be in ascending order");
            }
            uint[] workBuffer = new uint[arrayToBeQuantiled.Length];
            int shiftRightAmount = (sizeof(uint) * 8) - Log2ofPowerOfTwoRadix;
            SelectionAndPartitionRadixStableNotInPlaceMsdUIntInner_MSD(arrayToBeQuantiled, 0, arrayToBeQuantiled.Length, workBuffer, shiftRightAmount, k, 0, k.Length, threshold);
        }
    }

    namespace HPCsharpExperimental
    {
        static public partial class Algorithm
        {
            // !!!NOTE: This version does not currently work correctly and is not-in-place.

            // Process 16-bit digits at a time, since the count array fits in modern CPU cache.
            // TODO: This version needs to determine whether the current element being processed belongs to one of the k[] bins or not. If it doesn't, then it can be ignored/skipped. If it does, then it needs to be moved into the correct k[] bin. This can be done by doing a binary search of the k[] bins for the current element's digit. This should speed up the algorithm when there are many bins and only a few of them contain the k[] elements.
            //       There also may be a way to use a hash set to determine whether the current element being processed belongs to one of the k[] bins or not, which may be faster than doing a binary search when there are many k[] bins.
            //       C# has a HashSet class which is high performance for checking membership, but definitely need to compare performance versus binary search, since k[] should be in sorted order. A threshold can be used to switch between using a hash set and doing a binary search, where if the number of k[] bins is above the threshold, then use a hash set, otherwise do a binary search.
            //       A potential change will be needed to how the MoveOusideOfKthBinIn function works, since it currently assumes only one k[] bin, while now it may need to handle multiple k[] bins. One way to handle this is to have the MoveOusideOfKthBinIn function take in the k[] bins that are relevant for the current digit being processed, and then check whether the current element being processed belongs to one of those k[] bins or not, and if it does, then move it into the correct k[] bin.
            //       C# has an Array.BinarySearch method which can be used to do a binary search on the k[] bins, since they should be in sorted order (returns negative index if not found). This can be used to determine whether the current element being processed belongs to one of the k[] bins or not, and if it does, then which k[] bin it belongs to.
            //       A method for processing inside each k[] bin will also be needed, which will be similar to the current MoveOusideOfKthBinIn function, but it will need to handle multiple k[] bins, and move elements into the correct k[] bin based on their digit value for the current digit being processed.
            //       The way this k[] method will work is to process the region to the left of k[0], then process k[0] bin, then process the region between k[0] and k[1], then process k[1] bin, then process the region between k[1] and k[2], and so on, until all k[] bins have been processed. This way, all elements that belong to the k[] bins will be moved into the correct k[] bins, and all elements that do not belong to any of the k[] bins will be ignored/skipped.
            //       Followed by processing the region to the right of the last k[] bin. This way, all elements that belong to the k[] bins will be moved into the correct k[] bins, and all elements that do not belong to any of the k[] bins will be ignored/skipped.
            //       It may be possible to have a single method to move elements either outside of each bin or inside each bin, with the only difference is the need to skip the elements inside each bin which were moved there already when processing the elements to the left of the bin.
            // Each k[] value is the index of the desired element to be selected within the input array.
            private static void RadixSelectionWordInner(uint[] a, uint[] a_out, int first, int length, int shiftRightAmount, int[] k)
            {
                int last = first + length - 1;
                const int PowerOfTwoRadix_loc = 256 * 256;
                const int Log2ofPowerOfTwoRadix_loc = 16;
                const uint bitMask = PowerOfTwoRadix_loc - 1;

                var count = HPCsharp.Algorithm.HistogramOneWordComponent(a, first, last, shiftRightAmount);

                var startOfBin = new int[PowerOfTwoRadix_loc + 1];      // one more to hold the start of beyond the last bin, which is needed to determine the length of the last bin
                startOfBin[0] = first; startOfBin[PowerOfTwoRadix_loc] = last + 1;
                for (int i = 1; i <= PowerOfTwoRadix_loc; i++)          // one more to hold the start of beyond the last bin, which is needed to determine the length of the last bin
                    startOfBin[i] = startOfBin[i - 1] + count[i - 1];

                // kthBins will hold the bin number for each of the k[] full values (indexes) belongs to. These bins are the ones to drill down further into.
                // TODO: This seems wrong and can be simplified by doing shift and mask on the k[] values to determine which bin they belong to.
                var kthBins = new int[k.Length];
                int kthBin = 0;
                for (int i = 0; kthBin < PowerOfTwoRadix_loc; kthBin++)
                {
                    // TODO: Could the following two statements be eliminated by doing the two if statements below better - to cover the case of an empty bin? Also, copilot is suggesting using binary search here.
                    int binLength = startOfBin[kthBin + 1] - startOfBin[kthBin];
                    if (binLength == 0) continue; // skip empty bins
                    while (k[i] >= startOfBin[kthBin] && k[i] <= (startOfBin[kthBin + 1] - 1))  // TODO: This while loop can be simplified
                    {
                        kthBins[i++] = kthBin;
                        if (i == k.Length) break;
                    }
                }
                // Initialize all startOfBin's - for all of the k[] bins
                HashSet<uint> kthBinsHashSet = new HashSet<uint>();
                // TODO: This seems like it should be shifted and masked.
                for (int bin = 0; bin < kthBins.Length; bin++)  // collect the current digits of each of the k[] values
                    kthBinsHashSet.Add((uint)kthBins[bin]);
                // Look for the first location inside each of the k[] bins for the element which does not belong to that bin - i.e. the first element to be replaced in that bin
                for (int i = 0; i < kthBins.Length; i++)
                    for (int bin = kthBins[i]; startOfBin[bin] < startOfBin[bin + 1];)
                    {
                        if (((a[startOfBin[bin]] >> shiftRightAmount) & bitMask) != bin) break;
                        else a_out[startOfBin[bin]++] = a[startOfBin[bin]];  // Move the element that belongs in the bin into the bin of the output buffer
                    }
                // Move all elements to the left of each k[] bin which belong in one of the k[] bins into the bin it belongs to
                int _current_lob = first;  // _lob = left of bin
                for (int bin = 0; bin < kthBins.Length; bin++)
                {
                    MoveElementsLeftOfKthBinIntoBins(a, a_out, _current_lob, startOfBin[kthBins[bin]] - _current_lob, startOfBin, bin, kthBinsHashSet, shiftRightAmount, bitMask);
                    MoveElementsInsideKthBinIntoBins(a, a_out, kthBins, bin, startOfBin, startOfBin[kthBins[bin]] - _current_lob, kthBinsHashSet, shiftRightAmount, bitMask);
                    _current_lob = startOfBin[kthBins[bin] + 1];  // advance to the start of the next bin
                }

                if (shiftRightAmount > 0)          // end recursion when all the bits have been processes
                {
                    if (shiftRightAmount >= Log2ofPowerOfTwoRadix_loc) shiftRightAmount -= Log2ofPowerOfTwoRadix_loc;
                    else shiftRightAmount = 0;
                    // Only recurse into the bins that contains each of the k[] elements and if more than one element is in that bin
                    // Recurse into a bin once for all k[] elements that belong to that bin.
                    for (int bin = 0; bin < kthBins.Length; bin++)
                    {
                        if (((startOfBin[kthBins[bin] + 1] - startOfBin[kthBins[bin]]) > 1) && (kthBins[bin] != kthBins[bin + 1]))
                            RadixSelectionWordInner(a_out, a, startOfBin[kthBins[bin]], startOfBin[kthBins[bin] + 1] - startOfBin[kthBins[bin]], shiftRightAmount, k);
                    }
                }
            }
            // Move elements to the left of the k-th bin, the bin that k is in, which belong to one of the k[] bins into their respective bins, ignoring the elements that do not belong to any of the k[] bins.
            // This function is not-in-place since the move step can overwrite elements that need to move to their destination k[] bin.
            // Lob = left of bin
            private static void MoveElementsLeftOfKthBinIntoBins(uint[] a, uint[] aOut, int startOfLob, int lengthOfLob, int[] startOfBin, int bin, HashSet<uint> kthBinsHashSet, int shiftRightAmount, uint bitMask)
            {
                int endOfLob = startOfLob + lengthOfLob - 1;
                // Look for the start location inside each of the k[] bins for the element which does not belong to that bin - bin.e. the start element to be replaced in that bin
                for (; startOfBin[bin] < startOfBin[bin + 1]; startOfBin[bin]++)
                {
                    if (((a[startOfBin[bin]] >> shiftRightAmount) & bitMask) != bin) break;
                    else aOut[startOfBin[bin]] = a[startOfBin[bin]];  // Move the element that belongs in the bin into the bin of the output buffer
                }
                // Search for the element that belongs in one of the bins that k[] are in, to move into the bin where it belongs
                for (int _currentLob = startOfLob; _currentLob <= endOfLob; _currentLob++)
                {
                    uint digit = (a[_currentLob] >> shiftRightAmount) & bitMask;
                    if (kthBinsHashSet.Contains(digit))
                    {
                        aOut[startOfBin[digit]++] = a[_currentLob];    // Move the Lob element that belongs in the bin into its bin
                        Console.WriteLine("Moving element {0} from left of bin into bin {1}", a[_currentLob], digit);
                    }
                    else
                    {
                        aOut[_currentLob] = a[_currentLob];
                    }
                }
            }

            // The rest of the elements within the current bin need to be examined to see if they belong to any of the k[] bins (including the current bin).
            // If an element does, then if it belongs to the current bin, then it's left in place, and if it belongs to one of the other k[] bins, then it needs to be moved into that bin.
            // At start don't worry about making it in-place, just move the elements that belong to the other k[] bins into their respective bins. Later in-place can be accomplished in a similar method as in-place MSD Radix Sort, but with fewer bins.
            // TODO: Since this algorithm is not-in-place, all elements of this bin need to be moved into the output buffer, whether they belong to a k[]-th bin or not.
            private static void MoveElementsInsideKthBinIntoBins(uint[] a, uint[] aOut, int[] kthBins, int currentBin, int[] startOfBin, int lengthOfKthBin, HashSet<uint> kthBinsHashSet, int shiftRightAmount, uint bitMask)
            {
                for (int _currentIob = startOfBin[currentBin]; _currentIob < startOfBin[currentBin + 1]; _currentIob++) // Iob = inside of bin
                {
                    uint digit = (a[_currentIob] >> shiftRightAmount) & bitMask;
                    if (kthBinsHashSet.Contains(digit))
                    {
                        aOut[startOfBin[digit]++] = a[_currentIob]; // element belongs in one of the other k[] bins, so move it into that bin
                        Console.WriteLine("Moving element {0} from inside of bin into bin {1}", a[_currentIob], digit);
                    }
                    else
                    {
                        aOut[_currentIob] = a[_currentIob];
                    }
                }
            }
            /// <summary>
            /// Not-in-place Radix Selection Partition of the k[] elements in an array.
            /// Processes one word-digit (16-bits) of the arrayToBeSelected elements at a time.
            /// </summary>
            /// <param name="arrayToBeSelected">array that is to be selected from, and in which the result is stored</param>
            /// <param name="start">starting index of the subarray</param>
            /// <param name="length">length of the subarray</param>
            /// <param name="k">indexes of the desired element to be selected and partitioned by in low to high order</param>
            public static void SelectRadixWord(this uint[] arrayToBeSelected, Int32 start, Int32 length, Int32[] k)
            {
                if (arrayToBeSelected == null)
                    throw new ArgumentNullException(nameof(arrayToBeSelected));
                if (k == null)
                    throw new ArgumentNullException(nameof(k));
                if (start < 0 || length <= 0)
                    throw new ArgumentOutOfRangeException(nameof(k), "l or r are invalid");
                for (int i = 0; i < k.Length; i++)
                    if (k[i] < start || k[i] > (start + arrayToBeSelected.Length))
                        throw new ArgumentOutOfRangeException(nameof(k), "k[" + i + "] must be between start and (start + length)");
                const int Log2ofPowerOfTwoRadix_loc = 16;
                int shiftRightAmount = (sizeof(uint) / 2 * 16) - Log2ofPowerOfTwoRadix_loc;
                uint[] a_tmp = new uint[arrayToBeSelected.Length];

                RadixSelectionWordInner(arrayToBeSelected, a_tmp, start, length, shiftRightAmount, k);
            }
            /// <summary>
            /// Not-in-place Radix Selection Partition of the k[] elements in an array.
            /// Processes one word-digit (16-bits) of the arrayToBeSelected elements at a time.
            /// </summary>
            /// <param name="arrayToBeSelected">array that is to be selected from, and in which the result is stored</param>
            /// <param name="k">indexes of the desired elements to be selected and partitioned by in low to high order</param>
            public static void SelectRadixWord(this uint[] arrayToBeSelected, Int32[] k)
            {
                Console.WriteLine("Debug #1");
                if (arrayToBeSelected == null)
                    throw new ArgumentNullException(nameof(arrayToBeSelected));
                if (k == null)
                    throw new ArgumentNullException(nameof(k));
                if (arrayToBeSelected.Length <= 0)
                    throw new ArgumentOutOfRangeException(nameof(arrayToBeSelected.Length), "array length is invalid");
                for (int i = 0; i < k.Length; i++)
                {
                    if (k[i] < 0 || k[i] >= arrayToBeSelected.Length)
                        throw new ArgumentOutOfRangeException(nameof(k), "k[" + i + "] must be between 0 and (arrayToBeSelected.Length-1)");
                }
                const int Log2ofPowerOfTwoRadix_loc = 16;
                int shiftRightAmount = (sizeof(uint) / 2 * 16) - Log2ofPowerOfTwoRadix_loc;
                uint[] a_tmp = new uint[arrayToBeSelected.Length];

                Console.WriteLine("Debug #2");
                RadixSelectionWordInner(arrayToBeSelected, a_tmp, 0, arrayToBeSelected.Length, shiftRightAmount, k);
            }


        }
    }
}
