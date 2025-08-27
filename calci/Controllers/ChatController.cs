using calci.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Data;

namespace calci.Controllers
{
    public class ChatController : Controller
    {
        
        public IActionResult Index(Login l)
        {
            return View(l);
        }
        [HttpPost]
        public IActionResult Evaluate(string expression)
        {
            try
            {
                var result = EvaluateExpression(expression);
                var resultInWords = NumberToWords((int)result);

                return Json(new
                {
                    numericResult = result,
                    resultInWords = resultInWords
                });
            }
            catch
            {
                return Json(new
                {
                    numericResult = "Error",
                    resultInWords = "Invalid expression"
                });
            }
        }

        private double EvaluateExpression(string expression)
        {
            var table = new DataTable();
            return Convert.ToDouble(table.Compute(expression, ""));
        }

        private string NumberToWords(int number)
        {
            if (number == 0) return "zero";

            if (number < 0) return "minus " + NumberToWords(Math.Abs(number));

            var words = "";

            if ((number / 1000000) > 0)
            {
                words += NumberToWords(number / 1000000) + " million ";
                number %= 1000000;
            }

            if ((number / 1000) > 0)
            {
                words += NumberToWords(number / 1000) + " thousand ";
                number %= 1000;
            }

            if ((number / 100) > 0)
            {
                words += NumberToWords(number / 100) + " hundred ";
                number %= 100;
            }

            if (number > 0)
            {
                if (words != "") words += "and ";

                var unitsMap = new[]
                {
                    "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine",
                    "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen",
                    "seventeen", "eighteen", "nineteen"
                };
                var tensMap = new[]
                {
                    "zero", "ten", "twenty", "thirty", "forty", "fifty", "sixty", "seventy",
                    "eighty", "ninety"
                };

                if (number < 20)
                    words += unitsMap[number];
                else
                {
                    words += tensMap[number / 10];
                    if ((number % 10) > 0)
                        words += "-" + unitsMap[number % 10];
                }
            }

            return words.Trim();
        }
    }
}
