using System;
using System.Collections.Generic;
using System.Globalization;
using LP.Core.Models.Base;

namespace LP.Core.Helpers
{
    public static class ProtectorNumberHelper
    {
        private const int MaxCount = 100;

        private static readonly char[] Separators = { ',', ';', ' ', '\t' };

        /// <summary>Returns one greater than the maximum positive integer among the existing numbers, or 1 if there is none.</summary>
        public static int GetNextNumber(IEnumerable<string> existingNumbers)
        {
            if (existingNumbers == null) return 1;

            var max = 0;

            foreach (var value in existingNumbers)
            {
                if (AttributeValueHelper.TryParseNumber(value, out var number) && number > max)
                    max = number;
            }

            return max + 1;
        }

        /// <summary>
        /// Parses a list of lightning protector numbers and ascending ranges (such as "1, 2, 5-8") into distinct numbers
        /// in the order given.
        /// </summary>
        public static OperationResult<List<int>> Parse(string text)
        {
            var numbers = new List<int>();

            foreach (var item in (text ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            {
                var dash = item.IndexOf('-', 1);
                int first, last;

                if (dash < 0)
                {
                    if (!AttributeValueHelper.TryParseNumber(item, out first))
                        return Fail("'{0}' is not a lightning protector number.", item);

                    last = first;
                }
                else
                {
                    if (!AttributeValueHelper.TryParseNumber(item.Substring(0, dash), out first)
                        || !AttributeValueHelper.TryParseNumber(item.Substring(dash + 1), out last))
                        return Fail("'{0}' is not a range of lightning protector numbers.", item);

                    if (last < first)
                        return Fail("The range '{0}' must go from the smaller number to the larger one.", item);

                    if (last - first >= MaxCount)
                        return Fail("The range '{0}' is too long.", item);
                }

                AddRange(numbers, first, last);
            }

            return numbers.Count < 2
                ? Fail("Give at least two different lightning protector numbers.", text)
                : OperationResult<List<int>>.Ok(numbers);
        }

        private static void AddRange(List<int> numbers, int first, int last)
        {
            for (var number = first; number <= last; number++)
            {
                if (!numbers.Contains(number))
                    numbers.Add(number);
            }
        }

        private static OperationResult<List<int>> Fail(string format, string value) =>
            OperationResult<List<int>>.Fail(string.Format(CultureInfo.InvariantCulture, format, value));
    }
}
