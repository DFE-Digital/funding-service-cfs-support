using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using CsvHelper;

namespace CalculateFunding.DuplicateUKRPNDetector
{
    class Program
    {
        static void Main(string[] args)
        {

            using (var reader = new StreamReader("C:\\Dev\\Allocations\\CalculateFunding-Support\\providers\\provider_profiles.csv"))
            using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<ProviderRow>();

                Dictionary<string, bool> duplicateUkprns = new Dictionary<string, bool>();
                Dictionary<string, List<int>> lineNumberOfUkprns = new Dictionary<string, List<int>>();

                int lineNumber = 2;
                foreach (var record in records)
                {
                    if (!string.IsNullOrWhiteSpace(record.UKPRN))
                    {
                        if (!duplicateUkprns.ContainsKey(record.UKPRN))
                        {
                            duplicateUkprns.TryAdd(record.UKPRN, true);
                        }

                        if (!lineNumberOfUkprns.ContainsKey(record.UKPRN))
                        {
                            lineNumberOfUkprns.Add(record.UKPRN, new List<int>());
                        }

                        lineNumberOfUkprns[record.UKPRN].Add(lineNumber);
                    }

                    lineNumber++;
                }

                foreach (string duplicateUkprn in duplicateUkprns.Keys)
                {
                    Console.WriteLine("UKPRN: {0}: Line numbers {1}", duplicateUkprn, string.Join(", ", lineNumberOfUkprns[duplicateUkprn]));
                }
            }
        }
    }
}
