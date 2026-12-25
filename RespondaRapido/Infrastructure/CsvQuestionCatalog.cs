using System.Text;
using Microsoft.Extensions.Options;
using RespondaRapido.Domain;

namespace RespondaRapido.Infrastructure;

public interface IQuestionCatalog { IReadOnlyList<QuestionModule> Modules { get; } }

/// <summary>Cada CSV da pasta de perguntas é um módulo, com o nome do arquivo.</summary>
public sealed class CsvQuestionCatalog : IQuestionCatalog
{
    public IReadOnlyList<QuestionModule> Modules { get; }

    public CsvQuestionCatalog(IWebHostEnvironment env, IOptions<QuizSettings> settings, ILogger<CsvQuestionCatalog> logger)
    {
        var folder = Path.Combine(env.ContentRootPath, settings.Value.QuestionsFolder);
        if (!Directory.Exists(folder)) throw new DirectoryNotFoundException($"Pasta de perguntas não encontrada: {folder}");
        var modules = new List<QuestionModule>();
        foreach (var path in Directory.EnumerateFiles(folder, "*.csv"))
        {
            // Um arquivo com problema não impede de jogar com os outros.
            try
            {
                var module = CsvQuestionFile.Parse(Path.GetFileNameWithoutExtension(path), File.ReadLines(path), out var ignored);
                logger.LogInformation("{Module}: {Valid} perguntas; {Ignored} linhas ignoradas; desempate por {Tiebreak}",
                    module.Name, module.Questions.Count, ignored, module.Tiebreak == Tiebreak.Money ? "dinheiro" : "tempo");
                modules.Add(module);
            }
            catch (FormatException error) { logger.LogWarning("{File} ficou de fora: {Reason}", Path.GetFileName(path), error.Message); }
        }
        if (modules.Count == 0) throw new InvalidOperationException($"Nenhum arquivo de perguntas válido em {folder}");
        Modules = modules.OrderBy(m => m.Tiebreak).ThenBy(m => m.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
}

public static class CsvQuestionFile
{
    private static readonly string[] Required = ["PERGUNTA", "RESP1", "RESP2", "RESP3", "RESP4", "CERTA"];
    private static readonly Dictionary<string, string> SubjectNames = new()
    {
        ["C"] = "Ciências", ["G"] = "Geografia", ["H"] = "História", ["I"] = "Inglês", ["M"] = "Matemática", ["P"] = "Português", ["V"] = "Variedades",
    };

    /// <summary>Com a coluna DIFI, o módulo segue a escada do Show do Milhão; sem ela, vale acerto e tempo. MATERIA é opcional.</summary>
    public static QuestionModule Parse(string name, IEnumerable<string> lines, out int ignored)
    {
        ignored = 0;
        char? separator = null;
        Dictionary<string, int> columns = [];
        var questions = new List<QuizQuestion>();
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (separator is null)
            {
                separator = line.Contains(';') ? ';' : ',';
                if (!TrySplit(line, separator.Value, out var header)) throw new FormatException("cabeçalho inválido.");
                for (var i = 0; i < header.Length; i++) columns.TryAdd(header[i].Trim().Trim('\uFEFF').ToUpperInvariant(), i);
                var missing = Required.Where(column => !columns.ContainsKey(column)).ToArray();
                if (missing.Length > 0) throw new FormatException($"faltam as colunas {string.Join(", ", missing)}.");
                continue;
            }
            if (TrySplit(line, separator.Value, out var cells) && cells.Length == columns.Count && Read(questions.Count, cells, columns) is { } question) questions.Add(question);
            else ignored++;
        }
        if (questions.Count == 0) throw new FormatException("nenhuma pergunta válida.");
        var subjects = questions.Select(q => q.SubjectCode).Where(code => code.Length > 0).Distinct()
            .Select(code => new Subject(code, SubjectNames.GetValueOrDefault(code, code))).OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        return new QuestionModule(name, columns.ContainsKey("DIFI") ? Tiebreak.Money : Tiebreak.Time, questions, subjects);
    }

    private static QuizQuestion? Read(int id, string[] cells, Dictionary<string, int> columns)
    {
        string? Cell(string column) => columns.TryGetValue(column, out var index) ? cells[index].Trim() : null;
        var texts = Required.Select(column => Cell(column)!).ToArray();
        if (texts.Any(string.IsNullOrEmpty)) return null;
        var correct = texts[5].Length == 1 ? "1234".IndexOf(texts[5][0]) : -1;
        var (difficulty, subject) = (Cell("DIFI"), Cell("MATERIA"));
        if (correct < 0 || subject == "" || (difficulty is not null && difficulty is not ("A" or "B" or "C" or "D"))) return null;
        return new QuizQuestion(id, texts[0], texts[1..5], correct, difficulty?[0], subject ?? "");
    }

    private static bool TrySplit(string line, char separator, out string[] cells)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"') { field.Append('"'); i++; }
                else quoted = !quoted;
            }
            else if (ch == separator && !quoted) { fields.Add(field.ToString()); field.Clear(); }
            else field.Append(ch);
        }
        fields.Add(field.ToString());
        cells = quoted ? [] : fields.ToArray();
        return !quoted;
    }
}
