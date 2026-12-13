using Spectre.Console;
using Spectre.Console.Rendering;

namespace HeroesDataParser.Display.Tests;

[TestClass]
public class FilesProgressColumnTests
{
    private const string GreenAnsi = "\u001b[32m";
    private const string YellowAnsi = "\u001b[93m";

    [TestMethod]
    public void Render_TaskInProgress_DisplaysFilesFromStateWithoutColor()
    {
        // arrange
        ProgressTask task = CreateTask(completedFiles: 3, totalFiles: 10);

        // act
        string output = Render(task);

        // assert
        output.Should().Be("3/10 files");
    }

    [TestMethod]
    public void Render_FinishedWithAllFiles_DisplaysInGreen()
    {
        // arrange
        ProgressTask task = CreateTask(completedFiles: 10, totalFiles: 10);
        task.StopTask();

        // act
        string output = Render(task);

        // assert
        output.Should().Contain("10/10 files").And.Contain(GreenAnsi);
    }

    [TestMethod]
    public void Render_FinishedShortOfAllFiles_DisplaysInYellow()
    {
        // arrange
        ProgressTask task = CreateTask(completedFiles: 7, totalFiles: 10);
        task.StopTask();

        // act
        string output = Render(task);

        // assert
        output.Should().Contain("7/10 files").And.Contain(YellowAnsi);
    }

    [TestMethod]
    public void Render_ValueReachedMaxButFilesShort_DisplaysInYellow()
    {
        // arrange
        ProgressTask task = CreateTask(completedFiles: 9, totalFiles: 10);
        task.Value = task.MaxValue;

        // act
        string output = Render(task);

        // assert
        task.IsFinished.Should().BeTrue();
        output.Should().Contain("9/10 files").And.Contain(YellowAnsi);
    }

    [TestMethod]
    public void Render_NoState_DisplaysZeroFiles()
    {
        // arrange
        ProgressTask task = new(1, "Extracting", 100);

        // act
        string output = Render(task);

        // assert
        output.Should().Be("0/0 files");
    }

    private static ProgressTask CreateTask(int completedFiles, int totalFiles)
    {
        ProgressTask task = new(1, "Extracting", 100);
        task.State.Update<int>(FilesProgressColumn.TotalFilesKey, _ => totalFiles);
        task.State.Update<int>(FilesProgressColumn.CompletedFilesKey, _ => completedFiles);

        return task;
    }

    // with colors only when the task is finished, so the plain text of a task in progress can be compared as it is
    private static string Render(ProgressTask task)
    {
        TestConsole console = new();

        if (task.IsFinished)
            console.Colors(ColorSystem.Standard).EmitAnsiSequences();

        IRenderable renderable = new FilesProgressColumn().Render(RenderOptions.Create(console, console.Profile.Capabilities), task, TimeSpan.Zero);
        console.Write(renderable);

        return console.Output;
    }
}
