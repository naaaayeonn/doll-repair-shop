using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DollShop.Core.Spec;
using UnityEngine;

namespace DollShop.Editor
{
    public sealed class SpecDiagnostic
    {
        public bool error;
        public int chapter, row, line;
        public string message;
        public override string ToString() => $"[Game Spec] {chapter}장 표, {row}번째 줄 (md {line}행): {message}";
    }

    public sealed class GameSpecImportPlan : IDisposable
    {
        public readonly List<SpecDefinition> definitions = new List<SpecDefinition>();
        public readonly List<SpecRecord> overview = new List<SpecRecord>(), screens = new List<SpecRecord>();
        public readonly List<SpecDiagnostic> diagnostics = new List<SpecDiagnostic>();
        public int tables, tbdCount;
        public bool campaignSpec;
        public readonly List<SpecRecord> flags = new List<SpecRecord>(), choices = new List<SpecRecord>(), unlocks = new List<SpecRecord>(), stateFields = new List<SpecRecord>();
        public bool HasErrors => diagnostics.Any(d => d.error);
        public void Dispose() { foreach (var item in definitions) if (item != null) UnityEngine.Object.DestroyImmediate(item); }
    }

    public static class GameSpecMarkdown
    {
        private sealed class Row
        {
            public int chapter, index, line;
            public string section;
            public string[] headers, cells;
            public GameSpecImportPlan plan;
            public string Get(string column, string fallback = "")
            {
                int at = Array.FindIndex(headers, h => Key(h) == Key(column));
                if (at < 0) { Error("필수 열 '" + column + "'이 없습니다."); return fallback; }
                string value = cells[at];
                return IsTbd(value) || value == "-" || value.Length == 0 ? fallback : value;
            }
            public bool Pending(string column) => Get(column) == "";
            public void Error(string message) => Warn(message, true);
            public void Warn(string message, bool error = false) => plan.diagnostics.Add(new SpecDiagnostic {
                chapter = chapter, row = index, line = line, message = message, error = error });
            public float Number(string column, float fallback, bool annotation = false)
            {
                string value = Get(column);
                if (value == "") return fallback;
                if (annotation) value = Regex.Match(value, @"^[+-]?\d+(?:\.\d+)?").Value;
                if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float number) &&
                    !float.IsNaN(number) && !float.IsInfinity(number)) return number;
                Error($"'{column}'의 숫자 '{Get(column)}'를 읽을 수 없습니다."); return fallback;
            }
            public int Integer(string column, int fallback)
            {
                float n = Number(column, fallback);
                if (n != Math.Floor(n) || n < int.MinValue || n > int.MaxValue) { Error(column + "에는 정수가 필요합니다."); return fallback; }
                return (int)n;
            }
            public string Condition(string column)
            {
                string text = Get(column, "false");
                if (!ConditionParser.TryParse(text, out _, out string error)) Error(column + ": " + error);
                return text;
            }
            public string[] Ids(string column) => Get(column).Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x != "NONE").ToArray();
            public SpecField[] Fields() => headers.Select((header, i) => new SpecField { column = header, value = cells[i] }).ToArray();
            public SpecRecord Record() => new SpecRecord { chapter = chapter, tableRow = index, sourceLine = line, section = section, fields = Fields() };
        }

        private static string Key(string value) => Regex.Replace(value, @"\s+", "");
        public static bool IsTbd(string value) => Regex.IsMatch(value ?? "", @"^TBD(?:\b|\s|\()", RegexOptions.IgnoreCase);
        public static string Clean(string value) => Regex.Replace(value.Trim().Replace("\uFEFF", "").Replace("**", "").Replace("`", ""), @"\\(_|[^\w\s])", "$1").Replace("<br>", "\n").Replace("<br/>", "\n");
        public static string NormalizeLine(string value) => Regex.Replace(value.Trim(), @"^(?:>\s*)+", "");
        private static string[] Cells(string line)
        {
            string text = line.Trim();
            if (text.StartsWith("|")) text = text.Substring(1);
            if (text.EndsWith("|") && (text.Length < 2 || text[text.Length - 2] != '\\')) text = text.Substring(0, text.Length - 1);
            var result = new List<string>();
            var cell = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\\' && i + 1 < text.Length) { cell.Append(text[i]).Append(text[++i]); continue; }
                if (text[i] == '|') { result.Add(Clean(cell.ToString())); cell.Clear(); }
                else cell.Append(text[i]);
            }
            result.Add(Clean(cell.ToString()));
            return result.ToArray();
        }

        public static GameSpecImportPlan Parse(string markdown, string decisions = null)
        {
            var plan = new GameSpecImportPlan();
            var lines = (markdown ?? "").Replace("\r\n", "\n").Split('\n');
            int chapter = 0, rowIndex = 0;
            string section = "", fence = null;
            string[] headers = null;
            var seenChapters = new HashSet<int>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var actionRows = new List<Row>();
            var actionIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = NormalizeLine(lines[i]);
                if (line.StartsWith("```") || line.StartsWith("~~~")) { if (fence == null) fence = line.Substring(0, 3); else if (line.StartsWith(fence)) fence = null; continue; }
                if (fence != null) continue;
                var heading = Regex.Match(Clean(line), @"^#{2,3}\s+(\d+)(?:\.(\d+)(?:\.\d+)?)?(?:[.\s]|$)");
                if (heading.Success) { chapter = int.Parse(heading.Groups[1].Value); section = heading.Groups[2].Value; headers = null; rowIndex = 0; continue; }
                if (!line.StartsWith("|")) { headers = null; continue; }
                if (chapter < 1 || chapter > 8) continue;
                string[] cells = Cells(line);
                if (cells.All(c => Regex.IsMatch(c, @"^:?-{3,}:?$"))) continue;
                if (headers == null)
                {
                    headers = cells; rowIndex = 0; plan.tables++; seenChapters.Add(chapter);
                    if (headers.Select(Key).Distinct().Count() != headers.Length)
                        plan.diagnostics.Add(new SpecDiagnostic { chapter = chapter, line = i + 1, message = "중복된 열 이름이 있습니다.", error = true });
                    continue;
                }
                rowIndex++;
                var row = new Row { chapter = chapter, section = section, index = rowIndex, line = i + 1, headers = headers, cells = cells, plan = plan };
                if (cells.Length != headers.Length) { row.Error($"열 개수가 맞지 않습니다. 헤더 {headers.Length}개, 데이터 {cells.Length}개."); continue; }
                for (int col = 0; col < cells.Length; col++) if (IsTbd(cells[col]))
                { plan.tbdCount++; row.Warn($"TBD [{headers[col]}]: {cells[col]} → 임시 기본값/빈값 사용."); }
                bool Has(string name) => headers.Any(h => Key(h) == Key(name));
                if (chapter == 1) { plan.overview.Add(row.Record()); continue; }
                if (chapter == 8) { plan.screens.Add(row.Record()); continue; }
                if (chapter == 4 && Has("준수 ACTION")) { actionRows.Add(row); plan.campaignSpec = true; continue; }
                if (chapter == 4 && Has("true가 되는 조건")) { plan.flags.Add(row.Record()); plan.campaignSpec = true; continue; }
                if (chapter == 4 && !Has("수칙 문구 (책에 표시)") && !Has("이벤트 ID")) continue; // Design handoff, not a rule.
                if (chapter == 7 && Has("기록 필드")) { plan.choices.Add(row.Record()); continue; }
                if (chapter == 7 && Has("조건 또는 값")) { plan.unlocks.Add(row.Record()); continue; }
                if (chapter == 7 && Has("초기값")) { plan.stateFields.Add(row.Record()); continue; }
                if (chapter == 7 && !Has("발생 조건")) continue; // 7.4 is production notes, never subtitles.
                SpecDefinition definition = null;
                switch (chapter)
                {
                    case 2: definition = Stat(row); break;
                    case 3: definition = Event(row); break;
                    case 4: definition = Has("이벤트 ID") ? RuleEvent(row) : Rule(row); break;
                    case 5: definition = Doll(row); break;
                    case 6: definition = Day(row); break;
                    case 7: definition = Ending(row); break;
                }
                if (definition == null) continue;
                definition.id = chapter == 6 ? "DAY_" + ((DayData)definition).day.ToString("00") : row.Get(chapter == 4 && Has("이벤트 ID") ? "이벤트 ID" : "ID");
                definition.chapter = chapter; definition.tableRow = rowIndex; definition.sourceLine = i + 1; definition.sourceFields = row.Fields();
                if (!Regex.IsMatch(definition.id, @"^[A-Z][A-Z0-9_]*$")) row.Error("올바르지 않은 ID: '" + definition.id + "'.");
                else if (!ids.Add(definition.id)) row.Error("중복 ID: " + definition.id);
                plan.definitions.Add(definition);
            }
            foreach (var row in actionRows)
            {
                if (!actionIds.Add(row.Get("수칙 ID"))) { row.Error("준수 ACTION 수칙 ID가 중복되었습니다."); continue; }
                var rule = plan.definitions.OfType<RuleDef>().FirstOrDefault(r => r.id == row.Get("수칙 ID"));
                if (rule == null) { row.Error("준수 ACTION의 수칙을 찾을 수 없습니다."); continue; }
                rule.obeyAction = row.Get("준수 ACTION"); rule.route = row.Get("적용 루트");
                if (rule.route != "COMMON" && rule.route != "DOLL" && rule.route != "CORP") row.Error("알 수 없는 적용 루트.");
                SplitRule(rule, row);
            }
            if (plan.campaignSpec)
                foreach (var rule in plan.definitions.OfType<RuleDef>())
                    if (string.IsNullOrEmpty(rule.obeyAction)) plan.diagnostics.Add(new SpecDiagnostic { error = true, chapter = 4, line = rule.sourceLine, message = "수칙의 4.3 준수 ACTION이 없습니다: " + rule.id });
            if (decisions != null) GameSpecDecisions.Apply(plan, decisions);
            for (int c = 1; c <= 8; c++) if (!seenChapters.Contains(c))
                plan.diagnostics.Add(new SpecDiagnostic { chapter = c, message = "표를 찾을 수 없습니다. ## 장 번호와 표 헤더를 확인하세요.", error = true });
            ValidateReferences(plan);
            return plan;
        }

        private static EventDef RuleEvent(Row r)
        {
            var item = ScriptableObject.CreateInstance<EventDef>();
            item.condition = "false"; item.statId = r.Get("변경 스탯"); item.presentation = r.Get("실제 결과·연출");
            item.deltaPending = r.Pending("변화량");
            // TBD: game_spec 4.4장. Neutral placeholder, never a release balance value.
            item.delta = r.Number("변화량", 0); return item;
        }
        private static bool EntrySymbol(string id) => id == "RULE_ACTIVE" || id == "ROUTE" ||
            id.EndsWith("_EVENT", StringComparison.Ordinal) || id == "FLAG_VISITOR_PRESENT" ||
            id.StartsWith("FLAG_DAY", StringComparison.Ordinal) || id == "FLAG_FINAL_CHOICE_OPEN" ||
            // game_spec 4.5 defines these as scene lifecycle gates despite their names (open question R-05).
            id == "FLAG_INTERNAL_NOTE_FOUND" || id == "FLAG_DOLL_ASKS_PAIN";
        private static void SplitRule(RuleDef rule, Row row)
        {
            var entry = new List<string>(); var violation = new List<string>();
            string expression = rule.violationCondition;
            int start = 0, depth = 0;
            for (int i = 0; i <= expression.Length; i++)
            {
                if (i < expression.Length) { if (expression[i] == '(') depth++; else if (expression[i] == ')') depth--; }
                bool separator = i + 3 <= expression.Length && depth == 0 && expression.Substring(i, 3) == "AND" &&
                    i > 0 && char.IsWhiteSpace(expression[i - 1]) && i + 3 < expression.Length && char.IsWhiteSpace(expression[i + 3]);
                if (i != expression.Length && !separator) continue;
                string term = expression.Substring(start, i - start).Trim();
                if (!ConditionParser.TryParse(term, out var parsed, out var error)) { row.Error(error); return; }
                bool isEntry = parsed.Identifiers.All(EntrySymbol);
                if (!isEntry && parsed.Identifiers.Any(EntrySymbol)) { row.Error("진입/위반 변수가 섞인 조건을 명시적으로 분리해야 합니다: " + term); return; }
                (isEntry ? entry : violation).Add(term);
                if (separator) { i += 2; start = i + 1; }
            }
            rule.entryCondition = entry.Count == 0 ? "true" : string.Join(" AND ", entry);
            rule.violationCondition = violation.Count == 0 ? "false" : string.Join(" AND ", violation);
        }

        private static StatDef Stat(Row r)
        {
            // TBD: game_spec 2장. Temporary validation defaults; see Docs/tbd_list.md.
            var d = ScriptableObject.CreateInstance<StatDef>();
            string id = r.Get("ID");
            d.displayName = r.Get("이름", id);
            d.initialValue = r.Number("시작값", id == "STAT_SANITY" ? 100 : id == "STAT_TIME" ? 540 : id == "STAT_TIME_SPEED" ? 1.8f : 0);
            d.minimum = r.Number("최솟값", 0); d.maximum = r.Number("최댓값", id == "STAT_TIME" ? 1080 : 100);
            // A dash explicitly means unbounded, whereas TBD uses a safe range.
            int lo = Array.FindIndex(r.headers, h => Key(h) == Key("최솟값"));
            int hi = Array.FindIndex(r.headers, h => Key(h) == Key("최댓값"));
            d.hasMinimum = lo >= 0 && r.cells[lo] != "-"; d.hasMaximum = hi >= 0 && r.cells[hi] != "-";
            d.zeroResult = r.Get("0(또는 끝)이 되면"); d.displayMode = r.Get("화면 표시 방식"); d.description = r.Get("설명");
            if (d.hasMinimum && d.hasMaximum && d.maximum < d.minimum) r.Error("최댓값은 최솟값 이상이어야 합니다.");
            if ((d.hasMinimum && d.initialValue < d.minimum) || (d.hasMaximum && d.initialValue > d.maximum)) r.Error("시작값이 최솟값/최댓값 범위를 벗어났습니다.");
            if (id == "STAT_SANITY" && d.maximum <= 0) r.Error("정신력 최댓값은 0보다 커야 합니다.");
            if (id == "STAT_TIME_SPEED" && d.initialValue <= 0) r.Error("시간 배율은 0보다 커야 합니다.");
            return d;
        }
        private static EventDef Event(Row r)
        {
            var d = ScriptableObject.CreateInstance<EventDef>();
            d.displayName = r.Get("이벤트 이름"); d.condition = r.Condition("발생 조건"); d.statId = r.Get("바뀌는 수치");
            d.deltaPending = r.Pending("변화량");
            d.delta = r.Number("변화량", 0, true); d.presentation = r.Get("연출(화면/사운드)");
            string amount = r.Get("변화량"); var interval = Regex.Match(amount, @"\((\d+(?:\.\d+)?)분마다\)");
            if (interval.Success) { d.intervalMinutes = float.Parse(interval.Groups[1].Value, CultureInfo.InvariantCulture); if (d.intervalMinutes <= 0) r.Error("주기는 0보다 커야 합니다."); }
            else if (amount.Contains("(")) r.Error("반복 변화량 형식은 -5 (10분마다) 입니다.");
            string day = r.Get("발생 Day", "전체");
            if (day != "전체")
            {
                var range = Regex.Match(day, @"^(?:Day)?(\d+)(?:~(?:Day)?(\d*)|)$", RegexOptions.IgnoreCase);
                if (!range.Success) r.Error("발생 Day는 전체, Day3, Day3~ 또는 Day3~Day10 형식입니다.");
                else
                {
                    if (!int.TryParse(range.Groups[1].Value, out d.firstDay)) r.Error("발생 Day 숫자가 너무 큽니다.");
                    if (!day.Contains("~")) d.lastDay = d.firstDay;
                    else if (range.Groups[2].Value == "") d.lastDay = 10;
                    else if (!int.TryParse(range.Groups[2].Value, out d.lastDay)) r.Error("발생 Day 숫자가 너무 큽니다.");
                }
            }
            if (d.firstDay < 1 || d.lastDay > 10 || d.lastDay < d.firstDay) r.Error("발생 Day는 1~10 범위여야 합니다.");
            return d;
        }
        private static RuleDef Rule(Row r)
        {
            var d = ScriptableObject.CreateInstance<RuleDef>();
            d.day = r.Integer("Day", 1); d.order = r.Integer("순서", 1); d.text = r.Get("수칙 문구 (책에 표시)");
            string truth = r.Get("진짜/가짜", "진짜"); d.isTrue = truth == "진짜";
            if (truth != "진짜" && truth != "가짜") r.Error("진짜/가짜 열에는 진짜 또는 가짜를 쓰세요.");
            d.violationCondition = r.Condition("위반 판정 조건"); d.obeyEvents = r.Ids("지켰을 때").Where(x => x != "없음").ToArray();
            d.violationEvents = r.Ids("어겼을 때").Where(x => x != "없음").ToArray();
            d.placement = r.Get("표시 위치", "책 본문"); d.storyboard = r.Get("스토리보드 컷");
            if (d.day < 1 || d.day > 10 || d.order < 1) r.Error("Day는 1~10, 순서는 1 이상이어야 합니다.");
            if (d.placement != "책 본문" && d.placement != "쪽지") r.Error("표시 위치는 책 본문 또는 쪽지입니다.");
            return d;
        }
        private static DollDef Doll(Row r)
        {
            // TBD: game_spec 5장. Pending repair steps/time retain existing workbench data.
            var d = ScriptableObject.CreateInstance<DollDef>();
            d.displayName = r.Get("이름", r.Get("ID")); d.modelFile = r.Get("3D 모델"); d.figmaCharacter = r.Get("2D 캐릭터 (Figma)");
            d.firstDay = r.Integer("처음 등장 Day", 1); d.damage = r.Get("손상 부위"); d.symptoms = r.Get("이상 징후 / 특징");
            d.useExistingSteps = r.Pending("수리 단계 수"); d.useExistingSeconds = r.Pending("수리 제한 시간(초)");
            d.repairSteps = r.Integer("수리 단계 수", 2); d.repairSeconds = r.Number("수리 제한 시간(초)", 40); d.relatedRules = r.Ids("관련 수칙 ID");
            switch (d.modelFile)
            {
                case "teddy_bear_repair.glb": d.variant = "BEAR"; break;
                case "bunny_repair.glb": d.variant = "RABBIT"; break;
                case "frog_repair.glb": d.variant = "FROG"; break;
                case "sheep_repair.glb": d.variant = "SHEEP"; break;
                case "squirrel_repair.glb": d.variant = "SQUIRREL"; break;
                default: if (d.modelFile != "") r.Warn("모델 연결을 찾을 수 없습니다: " + d.modelFile + ". 기존 모델을 임시 사용합니다."); break;
            }
            if (d.firstDay < 1 || d.firstDay > 10 || d.repairSteps < 1 || d.repairSteps > 100 || d.repairSeconds <= 0)
                r.Error("인형은 Day 1~10, 수리 단계 1~100, 제한 시간 > 0이어야 합니다.");
            return d;
        }
        private static DayData Day(Row r)
        {
            // TBD: game_spec 6장. Temporary day defaults; decisions override daily sanity.
            var d = ScriptableObject.CreateInstance<DayData>();
            d.useStatStart = r.Pending("시작 시각(분)"); d.useStatEnd = r.Pending("종료 시각(분)"); d.useStatSanity = r.Pending("시작 정신력");
            d.day = r.Integer("Day", 1); d.startMinute = r.Number("시작 시각(분)", 540); d.endMinute = r.Number("종료 시각(분)", 1080);
            // A blank/TBD speed is resolved against STAT_TIME_SPEED after all tables have been parsed.
            d.minutesPerSecond = r.Number("시간 배율", 0); d.useStatSpeed = r.Pending("시간 배율");
            d.hasWork = r.Get("수리할 인형 ID") != "NONE"; d.carrySanity = r.Get("시작 정신력") == "전날 값 유지";
            d.initialSanity = d.carrySanity ? 100 : r.Number("시작 정신력", 100);
            d.dollIds = r.Ids("수리할 인형 ID"); d.ruleIds = r.Ids("새 수칙 ID");
            d.anomalyPercent = r.Number("이상 현상 확률(%)", 25); d.sanityDrainPerHour = r.Number("정신력 자연 감소(점/게임 1시간)", 1.1666667f);
            d.clearCondition = r.Get("클리어 조건"); d.clearAllDolls = d.clearCondition == "모든 인형 수리 완료";
            if (d.clearCondition != "" && !d.clearAllDolls && !ConditionParser.TryParse(d.clearCondition, out _, out string error)) r.Error("클리어 조건: " + error);
            d.notes = r.Get("비고");
            if (d.day < 1 || d.day > 10 || d.startMinute < 0 || d.endMinute <= d.startMinute || d.minutesPerSecond < 0 ||
                d.initialSanity < 0 || d.anomalyPercent < 0 || d.anomalyPercent > 100 || d.sanityDrainPerHour < 0)
                r.Error("Day 수치 범위 오류: Day 1~10, 종료 > 시작 (자정 이후는 1440 이상), 시간 배율 > 0, 확률 0~100, 정신력/감소량 >= 0.");
            // Explicit zero is valid only for authored non-work days; TBD resolves to the stat default.
            if (!r.Pending("시간 배율") && d.minutesPerSecond == 0 && d.hasWork) r.Error("업무일 시간 배율은 0보다 커야 합니다.");
            return d;
        }
        private static EndingDef Ending(Row r)
        {
            var d = ScriptableObject.CreateInstance<EndingDef>();
            d.kind = r.Get("종류", "엔딩"); d.displayName = r.Get("이름", r.Get("ID")); d.condition = r.Condition("발생 조건");
            d.timing = r.Get("판정 시점", "Day 종료 시"); d.storyboard = r.Get("연결 스토리보드 컷"); d.restartAt = r.Get("재시작 위치", "해당 Day 처음");
            if (d.kind == "게임오버" && d.restartAt != "해당 Day 처음" && d.restartAt != "Day1") r.Error("재시작 위치는 해당 Day 처음 또는 Day1입니다.");
            if (d.kind != "게임오버" && d.kind != "엔딩" && d.kind != "업무 실패" && d.kind != "히든 엔딩") r.Error("종류는 게임오버 또는 엔딩입니다.");
            if (d.kind == "게임오버" && d.timing != "즉시" && d.timing != "Day 종료 시" && !Regex.IsMatch(d.timing, @"^Day(?:[1-9]|10) 종료 시$")) r.Error("판정 시점은 즉시, Day 종료 시, Day10 종료 시 형식입니다.");
            return d;
        }
        private static void ValidateReferences(GameSpecImportPlan plan)
        {
            var byId = plan.definitions.GroupBy(d => d.id).ToDictionary(g => g.Key, g => g.First());
            Action<SpecDefinition, string, Type> check = (owner, id, type) => {
                if (id == "") return;
                if (!byId.TryGetValue(id, out var found) || found.GetType() != type)
                    plan.diagnostics.Add(new SpecDiagnostic { chapter = owner.chapter, row = owner.tableRow, line = owner.sourceLine, error = true, message = "참조 ID '" + id + "'를 " + type.Name + " 표에서 찾을 수 없습니다." });
            };
            var speed = plan.definitions.OfType<StatDef>().FirstOrDefault(s => s.id == "STAT_TIME_SPEED");
            var time = plan.definitions.OfType<StatDef>().FirstOrDefault(s => s.id == "STAT_TIME");
            var sanity = plan.definitions.OfType<StatDef>().FirstOrDefault(s => s.id == "STAT_SANITY");
            var symbols = new HashSet<string>(plan.definitions.OfType<StatDef>().Select(s => s.id)) {
                "RULE_ACTIVE", "ROUTE", "DAY_END_TIME", "META_CLEAR_COUNT", "RUN_INDEX", "ACTION", "RULE_BROKEN", "DAY", "종료시각", "클리어조건", "수리완료수", "전체인형수" };
            foreach (var row in plan.flags.Concat(plan.stateFields)) symbols.Add(row.Get("ID"));
            foreach (var record in plan.unlocks.Where(r => r.Get("ID").StartsWith("UNLOCK_", StringComparison.Ordinal)))
            {
                if (!ConditionParser.TryParse(record.Get("조건 또는 값"), out var unlockCondition, out var error))
                    plan.diagnostics.Add(new SpecDiagnostic { error = true, chapter = 7, line = record.sourceLine, message = error });
                else foreach (var symbol in unlockCondition.Identifiers) if (!symbols.Contains(symbol))
                    plan.diagnostics.Add(new SpecDiagnostic { error = true, chapter = 7, line = record.sourceLine, message = "해금 조건의 알 수 없는 변수: " + symbol });
            }
            foreach (var record in plan.choices)
                if (!symbols.Contains(record.Get("기록 필드"))) plan.diagnostics.Add(new SpecDiagnostic { error = true, chapter = 7, line = record.sourceLine, message = "선택 기록 필드가 상태 표에 없습니다." });
            foreach (var d in plan.definitions)
            {
                string expression = d is EventDef eventCondition ? eventCondition.condition : d is RuleDef ruleCondition ? ruleCondition.violationCondition
                    : d is EndingDef endingCondition ? endingCondition.condition : d is DayData dayCondition && !dayCondition.clearAllDolls ? dayCondition.clearCondition : "";
                if (expression != "" && ConditionParser.TryParse(expression, out var parsed, out _))
                    foreach (var symbol in parsed.Identifiers) if (!symbols.Contains(symbol))
                        plan.diagnostics.Add(new SpecDiagnostic { chapter = d.chapter, row = d.tableRow, line = d.sourceLine, error = true,
                            message = "알 수 없는 조건 변수 '" + symbol + "'. 수치 표의 ID 또는 ACTION/RULE_BROKEN/DAY/종료시각/클리어조건/수리완료수/전체인형수를 사용하세요." });
                if (d is EventDef e && e.statId != "NONE") check(d, e.statId, typeof(StatDef));
                if (d is RuleDef gate && ConditionParser.TryParse(gate.entryCondition, out var gateCondition, out _))
                    foreach (var symbol in gateCondition.Identifiers) if (!symbols.Contains(symbol))
                        plan.diagnostics.Add(new SpecDiagnostic { error = true, chapter = d.chapter, line = d.sourceLine, message = "알 수 없는 진입 변수: " + symbol });
                if (d is RuleDef r) foreach (var id in r.obeyEvents.Concat(r.violationEvents)) check(d, id, typeof(EventDef));
                if (d is DollDef doll) foreach (var id in doll.relatedRules) check(d, id, typeof(RuleDef));
                if (d is DayData day)
                {
                    if (day.useStatSpeed) day.minutesPerSecond = speed?.initialValue ?? 1.8f;
                    if (day.useStatStart) day.startMinute = time?.initialValue ?? 540;
                    if (day.useStatEnd) day.endMinute = time?.maximum ?? 1080;
                    if (day.useStatSanity) day.initialSanity = sanity?.initialValue ?? 100;
                    if (day.endMinute <= day.startMinute || day.initialSanity > (sanity?.maximum ?? 100))
                        plan.diagnostics.Add(new SpecDiagnostic { chapter = 6, row = day.tableRow, line = day.sourceLine, error = true, message = "기본값 적용 후 종료 시각/시작 정신력 범위를 확인하세요." });
                    foreach (var id in day.dollIds) check(d, id, typeof(DollDef));
                    foreach (var id in day.ruleIds) check(d, id, typeof(RuleDef));
                    foreach (var id in day.dollIds) if (byId.TryGetValue(id, out var item) && item is DollDef dollDef && dollDef.firstDay > day.day)
                        plan.diagnostics.Add(new SpecDiagnostic { chapter = 6, row = day.tableRow, line = day.sourceLine, error = true, message = id + "의 처음 등장 Day보다 먼저 배치했습니다." });
                }
            }
        }
    }
}
