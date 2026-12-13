using Spectre.Console.Rendering;

namespace HeroesDataParser.Display;

/// <summary>
/// A column that shows the bytes done and the total (e.g. <c>40.12 MiB / 79.39 MiB</c>), with <see cref="FileSizeFormatter"/>,
/// for a task whose value and max value are bytes.
/// </summary>
public sealed class ProgressSizeColumn : ProgressColumn
{
    public override IRenderable Render(RenderOptions options, ProgressTask task, TimeSpan deltaTime)
    {
        return new Text($"{FileSizeFormatter.Format((long)task.Value)} / {FileSizeFormatter.Format((long)task.MaxValue)}");
    }
}
