using System;
using System.Collections.Generic;
using System.IO;
using DollShop.View;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace DollShop.Tests
{
    public sealed class KoreanFontCoverageTests
    {
        [Test]
        public void StoryHasNoMissingGlyphs()
        {
            var theme = FontTheme.Current;
            Assert.That(theme, Is.Not.Null);
            Assert.That(theme.Body, Is.Not.Null);
            Assert.That(theme.Hand, Is.Not.Null);

            var story = File.ReadAllLines(Path.Combine(Application.dataPath, "..", "docs", "spec", "story.md"));
            var missing = new SortedSet<string>();
            var checkedCharacters = new HashSet<(FontRoleKind Role, int Codepoint)>();
            foreach (var original in story)
            {
                var line = original.Trim();
                bool handwritten = line.StartsWith("#") &&
                    (line.Contains("일차") || line.Contains("엔딩") || line.Contains("인형수선소"))
                    || line.Contains("쪽지") && (line.Contains("“") || line.Contains("「"));
                var role = handwritten ? FontRoleKind.Hand : FontRoleKind.Body;
                var font = theme.Get(role);

                for (int i = 0; i < line.Length; i++)
                {
                    int codepoint = char.ConvertToUtf32(line, i);
                    string character = char.ConvertFromUtf32(codepoint);
                    i += character.Length - 1;
                    if (char.IsWhiteSpace(character, 0) || !checkedCharacters.Add((role, codepoint)))
                        continue;

                    if (font.HasCharacters(character, out uint[] _, true, true))
                        continue;

                    bool found = false;
                    foreach (var fallback in TMP_Settings.fallbackFontAssets)
                    {
                        if (fallback == null || fallback == font) continue;
                        if (!fallback.HasCharacters(character, out uint[] _, true, true)) continue;
                        found = true;
                        break;
                    }

                    if (!found) missing.Add($"{role}: {character} (U+{codepoint:X4})");
                }
            }

            Assert.That(checkedCharacters.Count, Is.GreaterThan(0));
            Assert.That(missing, Is.Empty, string.Join(Environment.NewLine, missing));
        }
    }
}
