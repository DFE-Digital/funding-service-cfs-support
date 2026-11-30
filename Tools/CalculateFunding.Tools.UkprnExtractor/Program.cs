using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using OfficeOpenXml;
using System.Configuration;

namespace CalculateFunding.Tools.UkprnExtractor
{
    class Program
    {
        public static int colCount;
        public static int rowCount;
        static void Main(string[] args)
        {
            string providerFileLocn = ConfigurationManager.AppSettings["fileLocation"];
            string successorUKPRNHeader = ConfigurationManager.AppSettings["SuccessorUKPRNHeaderValue"];
            string successorURNHeader = ConfigurationManager.AppSettings["SuccessorURNHeaderrValue"];
            string URNHeader = ConfigurationManager.AppSettings["URNHeaderValue"];
            string UKPRNHeader = ConfigurationManager.AppSettings["UKPRNHeaderValue"];
            int UKPRNUpdatedCount = 0;

            Console.WriteLine("Starting the process...");
            try
            {
                var package = new ExcelPackage(new FileInfo(providerFileLocn));

                ExcelWorksheet workSheet = package.Workbook.Worksheets[1];

                if (workSheet != null)
                {
                    colCount = workSheet.Dimension.End.Column;
                    rowCount = workSheet.Dimension.End.Row;
                }

                //Get the details of header names
                List<Data> headerColNamesList = new List<Data>();
                List<string> headerList = new List<string>();
                headerColNamesList = ConstructHeaderList(workSheet, 1);

                // headerColNamesList.ForEach(Data => Console.WriteLine("Column:" + Data.Id.ToString() + " Value:" + Data.Value));

                var matchedSuccessorURNHeader = headerColNamesList.FirstOrDefault(x => x.Value.Equals(successorURNHeader));

                if (matchedSuccessorURNHeader.Id > 0)
                {
                    //Get the values of successor URNs
                    int successorURNColIndex = matchedSuccessorURNHeader.Id;

                    List<Data> successorURNValues = ReadValuesFromColumn(workSheet, successorURNColIndex);
                    //successorURNValues.ForEach(Data => Console.WriteLine("Row:" + Data.Id.ToString() + " Value:" + Data.Value));

                    var matchedURNHeader = headerColNamesList.FirstOrDefault(x => x.Value.Equals(URNHeader));

                    if (matchedURNHeader.Id > 0)
                    {
                        int URNColIndex = matchedURNHeader.Id;
                        List<Data> URNList = ReadValuesFromColumn(workSheet, URNColIndex);
                        //URNList.ForEach(Data => Console.WriteLine("Row:" + Data.Id.ToString() + " URN Value:" + Data.Value));

                        //For each value of Successor URN find position of that URN in URN column
                        foreach (Data item in successorURNValues)
                        {
                            if (item.Value != null)
                            {
                                var findItem = item.Value;
                                var positionToWrite = item.Id;

                                //find position in URN column
                                var matchedURNValue = URNList.FirstOrDefault(x => x.Value.Equals(findItem));

                                int URNPostn = matchedURNValue.Id;

                                //Console.WriteLine("position of value :" + findItem + " is : " + URNPostn);
                                //Console.ReadLine();

                                // Now go and find the UKPRN of this URN value using the corresponding position
                                var matchedUKPRNHeader = headerColNamesList.FirstOrDefault(x => x.Value.Equals(UKPRNHeader));

                                if (matchedUKPRNHeader.Id > 0)
                                {
                                    List<Data> UKPRNList = ReadValuesFromColumn(workSheet, matchedUKPRNHeader.Id);
                                    //UKPRNList.ForEach(Data => Console.WriteLine("Row:" + Data.Id.ToString() + " Value:" + Data.Value));

                                    var matchedUKPRNValue = UKPRNList.FirstOrDefault(x => x.Id.Equals(URNPostn));

                                    //Console.WriteLine("The value of UKPRN for this URN is : " + matchedUKPRNValue.Value);
                                    //Console.ReadLine();

                                    // Write this value in to the corresponding column against that succesor urn 
                                    var matchedSuccessorUKPRNHeader = headerColNamesList.FirstOrDefault(x => x.Value.Equals(successorUKPRNHeader));

                                    workSheet.Cells[positionToWrite, matchedSuccessorUKPRNHeader.Id].Value = matchedUKPRNValue.Value;

                                    using (var range = workSheet.Cells[positionToWrite, matchedSuccessorUKPRNHeader.Id])
                                    {
                                        range.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
                                        range.Style.Font.Color.SetColor(Color.Black);
                                    }
                                    package.Save();
                                    UKPRNUpdatedCount++;
                                }

                            }

                        }
                    }
                }
                Console.WriteLine("Finished updating " +UKPRNUpdatedCount +" records to the file");
                Console.ReadLine();
            }
            catch (IOException ioEx)
            {
                Console.WriteLine(ioEx.ToString());
                Console.WriteLine(ioEx.Message);
                Console.ReadLine();
            }
            catch (NullReferenceException nullEx)
            {
                Console.WriteLine(nullEx.ToString());
                Console.WriteLine(nullEx.Message);
                Console.ReadLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                Console.WriteLine("Exception occurred :" + ex.Message + ex.InnerException + ex.StackTrace);
                Console.ReadLine();
            }

        }

        /**
         * Method to construct list of Header values
         * */
        public static List<Data> ConstructHeaderList(ExcelWorksheet workSheet, int row)
        {
            List<Data> headerValues = new List<Data>();

            for (int i = row; ;)
            {
                for (int j = 1; j <= colCount; j++)
                {
                    Data d1 = new Data();
                    d1.Id = j;
                    d1.Value = workSheet.Cells[i, j].Value;
                    headerValues.Add(d1);
                }
                return headerValues;
            }
        }

        public static StringBuilder ReadValuesFromGivenColumn(ExcelWorksheet workSheet, int column)
        {
            StringBuilder ColValues = new StringBuilder();
            for (int j = column; ;)
            {
                // ignoring first row as its a header
                for (int i = 2; i <= workSheet.Dimension.End.Row; i++)
                {
                    if ((workSheet.Cells[i, j].Value) != null)
                    {
                        // Read column values 
                        ColValues.AppendLine(workSheet.Cells[i, j].Value.ToString());
                    }
                }
                return ColValues;
            }
        }

        public static List<Data> ReadValuesFromColumn(ExcelWorksheet workSheet, int column)
        {
            List<Data> ColValues = new List<Data>();
            for (int j = column; ;)
            {
                // ignoring first row as its a header
                for (int i = 2; i <= workSheet.Dimension.End.Row; i++)
                {

                    Data d1 = new Data();
                    d1.Id = i;
                    d1.Value = workSheet.Cells[i, j].Value;

                    // Read column values 
                    ColValues.Add(d1);
                }

                return ColValues;
            }
        }

        public struct Data
        {
            public int Id { get; set; }
            public object Value { get; set; }
        }
        public static void writeLineOnConsole(string txt, StringBuilder sb)
        {
            Console.WriteLine(txt);
            Console.WriteLine(sb.ToString());
            Console.ReadLine();
        }
    }
}
