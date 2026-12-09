using System;
using System.Collections.Generic;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Remote;

namespace NUnitSelenium
{
    // Two fixtures run in parallel, which fits the 2 parallel sessions of a free plan.
    [TestFixture("chrome", "latest", "Windows 11")]
    [TestFixture("firefox", "latest", "Windows 11")]
    [Parallelizable(ParallelScope.Fixtures)]
    public class NUnitSeleniumSample
    {
        private static readonly Uri HubUrl = new Uri("https://hub.lambdatest.com/wd/hub");
        private static readonly TimeSpan SessionStartTimeout = TimeSpan.FromMinutes(10);

        private readonly string browser;
        private readonly string version;
        private readonly string os;
        private IWebDriver? driver;

        public NUnitSeleniumSample(string browser, string version, string os)
        {
            this.browser = browser;
            this.version = version;
            this.os = os;
        }

        [SetUp]
        public void Init()
        {
            var ltOptions = new Dictionary<string, object>
            {
                ["username"] = RequiredEnv("LT_USERNAME"),
                ["accessKey"] = RequiredEnv("LT_ACCESS_KEY"),
                ["build"] = Environment.GetEnvironmentVariable("LT_BUILD") ?? "NUnit Selenium sample",
                ["name"] = $"{TestContext.CurrentContext.Test.Name} on {browser} {version}, {os}",
            };
            if (bool.TryParse(Environment.GetEnvironmentVariable("LT_TUNNEL"), out var tunnel) && tunnel)
            {
                ltOptions["tunnel"] = true;
            }

            DriverOptions options = browser switch
            {
                "chrome" => new ChromeOptions(),
                "firefox" => new FirefoxOptions(),
                _ => throw new ArgumentException($"Unsupported browser '{browser}', use chrome or firefox"),
            };
            options.BrowserVersion = version;
            options.PlatformName = os;
            options.AddAdditionalOption("LT:Options", ltOptions);

            driver = new RemoteWebDriver(HubUrl, options.ToCapabilities(), SessionStartTimeout);
            driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(10);
        }

        [Test]
        public void TodoTest()
        {
            driver!.Navigate().GoToUrl("https://www.testmuai.com/selenium-playground/todo-app/");

            IWebElement first = driver.FindElement(By.Name("li1"));
            IWebElement second = driver.FindElement(By.Name("li2"));
            first.Click();
            second.Click();
            Assert.That(first.Selected, Is.True, "first todo is ticked after clicking it");
            Assert.That(second.Selected, Is.True, "second todo is ticked after clicking it");

            driver.FindElement(By.Id("sampletodotext")).SendKeys("Yey, Let's add it to list");
            driver.FindElement(By.Id("addbutton")).Click();
            string added = driver.FindElement(By.XPath("//input[@name='li6']/following-sibling::span")).Text;
            Assert.That(added, Is.EqualTo("Yey, Let's add it to list"), "text of the new 6th todo item");
        }

        [TearDown]
        public void Cleanup()
        {
            if (driver == null)
            {
                return;
            }
            bool passed = TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Passed;
            try
            {
                // Marks the test passed or failed on the LambdaTest dashboard.
                ((IJavaScriptExecutor)driver).ExecuteScript("lambda-status=" + (passed ? "passed" : "failed"));
            }
            finally
            {
                driver.Quit();
            }
        }

        private static string RequiredEnv(string name) =>
            Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
                ? value
                : throw new InvalidOperationException($"Set {name} before running the tests (see README).");
    }
}
