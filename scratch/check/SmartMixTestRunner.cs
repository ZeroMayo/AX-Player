// Smart Mix visual test NUnit runner (in-process)
using System;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using NUnit.Engine;

public static class SmartMixTestRunner
{
    public static int Main(string[] args)
    {
        string testDll = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "AXPlayer.App.Tests.dll"));
        Console.WriteLine("test assembly: " + testDll);

        var package = new TestPackage(testDll);
        package.AddSetting("ProcessModel", "InProcess");
        package.AddSetting("ShadowCopyFiles", "false");
        package.AddSetting("DisposeRunners", "true");

        using var engine = TestEngineActivator.CreateInstance();
        using var runner = engine.GetRunner(package);

        if (args.Length > 0 && args[0] == "explore")
        {
            XmlNode all = runner.Explore(TestFilter.Empty);
            var doc = XDocument.Parse(all.OuterXml);
            var names = new System.Collections.Generic.List<string>();
            foreach (var n in doc.Descendants("test-case"))
                names.Add(n.Attribute("fullname")?.Value ?? n.Attribute("name")?.Value ?? "");
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "all-test-names.txt"), string.Join("\n", names));
            Console.WriteLine("explored " + names.Count + " test names");
            return 0;
        }

        var filter = new TestFilter("<filter><test re=\".*TestSceneSmartMix.*\"/></filter>");
        if (args.Length > 0 && args[0] == "all")
            filter = TestFilter.Empty;
        else if (args.Length > 0 && args[0].EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            filter = new TestFilter(File.ReadAllText(args[0]));
        else if (args.Length > 0)
            filter = new TestFilter(args[0]);

        XmlNode result = runner.Run(null, filter);
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "smartmix-test-result.xml"), result.OuterXml);

        var resultDoc = XDocument.Parse(result.OuterXml);
        int failed = int.Parse(resultDoc.Root.Attribute("failed")?.Value ?? "0");
        int passed = int.Parse(resultDoc.Root.Attribute("passed")?.Value ?? "0");
        int skipped = int.Parse(resultDoc.Root.Attribute("skipped")?.Value ?? "0");
        Console.WriteLine($"RESULT passed={passed} failed={failed} skipped={skipped}");
        Console.WriteLine(result.OuterXml);

        return failed == 0 && passed > 0 ? 0 : 1;
    }
}
