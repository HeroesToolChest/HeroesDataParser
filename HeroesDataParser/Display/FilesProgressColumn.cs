using Spectre.Console.Rendering;

namespace HeroesDataParser.Display;

/// <summary>
/// A column that shows how many files are done out of all of them (e.g. <c>120/126 files</c>), from the task's <see cref="ProgressTask.State"/>,
/// so the task's own value can count something else, such as bytes.
/// </summary>
/// <remarks>
/// Set <see cref="TotalFilesKey"/> when the task is added, and update <see cref="CompletedFilesKey"/> as each file is done.
/// </remarks>
public sealed class FilesProgressColumn : ProgressColumn
{
    /// <summary>
    /// The <see cref="ProgressTask.State"/> key of the number of files done.
    /// </summary>
    public const string CompletedFilesKey = "files.completed";

    /// <summary>
    /// The <see cref="ProgressTask.State"/> key of the number of files in all.
    /// </summary>
    public const string TotalFilesKey = "files.total";

    /// <summary>
    /// Gets or sets the style for a finished task that did all of its files.
    /// </summary>
    public Style CompletedStyle { get; set; } = Color.Green;

    /// <summary>
    /// Gets or sets the style for a finished task that did not do all of its files.
    /// </summary>
    public Style IncompletedStyle { get; set; } = Color.Yellow;

    public override IRenderable Render(RenderOptions options, ProgressTask task, TimeSpan deltaTime)
    {
        int completedFiles = task.State.Get<int>(CompletedFilesKey);
        int totalFiles = task.State.Get<int>(TotalFilesKey);

        Style style;

        if (!task.IsFinished)
            style = Style.Plain;
        else if (completedFiles >= totalFiles)
            style = CompletedStyle;
        else
            style = IncompletedStyle;

        return new Text($"{completedFiles}/{totalFiles} files", style);
    }
}
