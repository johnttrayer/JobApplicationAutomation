using System.IO.Compression;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;

namespace JobApplicationAutomation.Services.Services;

/// <summary>
/// Creates an editable, ATS-friendly Word document without an external document dependency.
/// Formatting is applied with standard Word paragraph styles so the content remains editable.
/// </summary>
public static class WordResumeDocumentBuilder
{
    public static byte[] Build(string resumeText)
    {
        if (string.IsNullOrWhiteSpace(resumeText))
            throw new ArgumentException("Resume text is required.", nameof(resumeText));

        using var memory = new MemoryStream();
        using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddEntry(archive, "[Content_Types].xml", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
                  <Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/>
                  <Override PartName="/word/settings.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml"/>
                </Types>
                """);
            AddEntry(archive, "_rels/.rels", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
                </Relationships>
                """);
            AddEntry(archive, "word/_rels/document.xml.rels", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
                  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/settings" Target="settings.xml"/>
                </Relationships>
                """);
            AddEntry(archive, "word/settings.xml", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <w:settings xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
                  <w:defaultTabStop w:val="720"/>
                  <w:doNotTrackMoves/>
                  <w:doNotTrackFormatting/>
                </w:settings>
                """);
            AddEntry(archive, "word/styles.xml", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
                  <w:docDefaults>
                    <w:rPrDefault><w:rPr><w:rFonts w:ascii="Aptos" w:hAnsi="Aptos" w:eastAsia="Aptos"/><w:color w:val="222222"/><w:sz w:val="18"/></w:rPr></w:rPrDefault>
                    <w:pPrDefault><w:pPr><w:widowControl/><w:spacing w:after="20" w:line="200" w:lineRule="auto"/></w:pPr></w:pPrDefault>
                  </w:docDefaults>
                  <w:style w:type="paragraph" w:default="1" w:styleId="Normal">
                    <w:name w:val="Normal"/><w:rPr><w:rFonts w:ascii="Aptos" w:hAnsi="Aptos"/><w:sz w:val="18"/><w:color w:val="222222"/></w:rPr>
                  </w:style>
                  <w:style w:type="paragraph" w:styleId="CandidateName">
                    <w:name w:val="Candidate Name"/><w:basedOn w:val="Normal"/>
                    <w:pPr><w:jc w:val="center"/><w:spacing w:before="0" w:after="35"/></w:pPr>
                    <w:rPr><w:b/><w:sz w:val="34"/><w:color w:val="17365D"/></w:rPr>
                  </w:style>
                  <w:style w:type="paragraph" w:styleId="ContactLine">
                    <w:name w:val="Contact Line"/><w:basedOn w:val="Normal"/>
                    <w:pPr><w:jc w:val="center"/><w:spacing w:after="100"/></w:pPr>
                    <w:rPr><w:sz w:val="18"/><w:color w:val="555555"/></w:rPr>
                  </w:style>
                  <w:style w:type="paragraph" w:styleId="Heading1">
                    <w:name w:val="heading 1"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/>
                    <w:pPr><w:keepNext/><w:keepLines/><w:spacing w:before="100" w:after="30"/><w:pBdr><w:bottom w:val="single" w:sz="7" w:space="3" w:color="4472C4"/></w:pBdr></w:pPr>
                    <w:rPr><w:b/><w:sz w:val="22"/><w:color w:val="1F4E79"/></w:rPr>
                  </w:style>
                  <w:style w:type="paragraph" w:styleId="EmployerHeading">
                    <w:name w:val="Employer Heading"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/>
                    <w:pPr><w:keepNext/><w:spacing w:before="40" w:after="0"/></w:pPr>
                    <w:rPr><w:b/><w:sz w:val="20"/><w:color w:val="222222"/></w:rPr>
                  </w:style>
                  <w:style w:type="paragraph" w:styleId="BulletPoint">
                    <w:name w:val="Resume Bullet"/><w:basedOn w:val="Normal"/>
                    <w:pPr><w:ind w:left="300" w:hanging="180"/><w:spacing w:after="10" w:line="195" w:lineRule="auto"/></w:pPr>
                  </w:style>
                  <w:style w:type="paragraph" w:styleId="ResumeSubheading">
                    <w:name w:val="Resume Subheading"/><w:basedOn w:val="Normal"/>
                    <w:pPr><w:keepNext/><w:spacing w:after="5"/></w:pPr>
                    <w:rPr><w:i/><w:sz w:val="18"/><w:color w:val="555555"/></w:rPr>
                  </w:style>
                  <w:style w:type="paragraph" w:styleId="EarlierCareerCompact">
                    <w:name w:val="Earlier Career Compact"/><w:basedOn w:val="Normal"/>
                    <w:pPr><w:keepLines/><w:spacing w:after="25" w:line="195" w:lineRule="auto"/></w:pPr>
                    <w:rPr><w:sz w:val="17"/><w:color w:val="333333"/></w:rPr>
                  </w:style>
                </w:styles>
                """);

            var paragraphs = new StringBuilder();
            string[] lines = CompactEarlierExperience(
                resumeText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'));
            int nonEmptyLineNumber = 0;

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.Length == 0)
                {
                    paragraphs.Append("<w:p><w:pPr><w:spacing w:after=\"25\"/></w:pPr></w:p>");
                    continue;
                }

                nonEmptyLineNumber++;
                string style = "Normal";
                string content = line;
                bool bold = false;

                if (nonEmptyLineNumber == 1)
                {
                    style = "CandidateName";
                }
                else if (nonEmptyLineNumber == 2 &&
                         (line.Contains('@') || line.Contains('|') || Regex.IsMatch(line, @"\d{3}[-.) ]\d{3}")))
                {
                    style = "ContactLine";
                }
                else if (IsSectionHeading(line))
                {
                    style = "Heading1";
                }
                else if (line.StartsWith("EARLY CAREER: ", StringComparison.Ordinal))
                {
                    style = "EarlierCareerCompact";
                    content = line["EARLY CAREER: ".Length..];
                }
                else if (line.StartsWith("• ", StringComparison.Ordinal) ||
                         line.StartsWith("- ", StringComparison.Ordinal))
                {
                    style = "BulletPoint";
                    content = "• " + line[2..].Trim();
                }
                else if (line.Contains(" | ", StringComparison.Ordinal) && line.Length <= 180)
                {
                    style = "EmployerHeading";
                    bold = true;
                }
                else if (LooksLikeLocationAndDates(line))
                {
                    style = "ResumeSubheading";
                }

                string escaped = SecurityElement.Escape(content) ?? string.Empty;
                string runProperties = bold ? "<w:rPr><w:b/></w:rPr>" : string.Empty;
                paragraphs.Append($"<w:p><w:pPr><w:pStyle w:val=\"{style}\"/></w:pPr><w:r>{runProperties}<w:t xml:space=\"preserve\">{escaped}</w:t></w:r></w:p>");
            }

            string documentXml = $"""
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
                  <w:body>{paragraphs}
                    <w:sectPr>
                      <w:pgSz w:w="12240" w:h="15840"/>
                      <w:pgMar w:top="500" w:right="720" w:bottom="500" w:left="720" w:header="250" w:footer="250" w:gutter="0"/>
                    </w:sectPr>
                  </w:body>
                </w:document>
                """;
            AddEntry(archive, "word/document.xml", documentXml);
        }
        return memory.ToArray();
    }

    private static string[] CompactEarlierExperience(string[] lines)
    {
        int sectionIndex = Array.FindIndex(lines, line =>
            line.Trim().Equals("EARLIER EXPERIENCE", StringComparison.OrdinalIgnoreCase));
        if (sectionIndex < 0) return lines;

        var result = new List<string>(lines.Take(sectionIndex + 1));
        int i = sectionIndex + 1;
        while (i < lines.Length)
        {
            if (!IsEmployerHeading(lines[i]))
            {
                result.Add(lines[i]);
                i++;
                continue;
            }

            var run = new List<string> { lines[i].Trim() };
            int next = i + 1;
            while (next < lines.Length && IsEmployerHeading(lines[next]))
            {
                run.Add(lines[next].Trim());
                next++;
            }

            // Compress only three or more consecutive early-career entries that have
            // no accomplishment bullets. Preserve each employer, title, and date.
            if (run.Count >= 3)
                result.Add("EARLY CAREER: " + string.Join("  •  ", run));
            else
                result.AddRange(run);

            i = next;
        }
        return result.ToArray();
    }

    private static bool IsEmployerHeading(string line) =>
        !string.IsNullOrWhiteSpace(line) &&
        !line.TrimStart().StartsWith("•", StringComparison.Ordinal) &&
        !line.TrimStart().StartsWith("-", StringComparison.Ordinal) &&
        line.Length <= 180 &&
        line.Contains(" | ", StringComparison.Ordinal) &&
        Regex.IsMatch(line, @"\b(19|20)\d{2}\b");

    private static bool IsSectionHeading(string line) =>
        line.Length <= 70 &&
        line == line.ToUpperInvariant() &&
        Regex.IsMatch(line, "[A-Z]") &&
        !line.StartsWith("•", StringComparison.Ordinal);

    private static bool LooksLikeLocationAndDates(string line) =>
        line.Length <= 140 &&
        (Regex.IsMatch(line, @"\b(19|20)\d{2}\b") ||
         Regex.IsMatch(line, @"\b(Present|Current)\b", RegexOptions.IgnoreCase)) &&
        !line.StartsWith("•", StringComparison.Ordinal);

    private static void AddEntry(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content);
    }
}
