using StatefulBar.Core.Git;

namespace StatefulBar.Core.Tests.Git;

/// <summary>Undo in the changes panel (<see cref="GitService.DiscardAsync"/>) and multi-line commit messages.</summary>
public class GitDiscardTests
{
    private static async Task<GitChangedFile> ChangeAsync(GitTestRepo repo, string path)
    {
        var changes = await repo.Service.GetChangesAsync(repo.Root, CancellationToken.None);
        return Assert.Single(changes.Files, f => f.Path == path);
    }

    private static async Task<int> ChangedCountAsync(GitTestRepo repo) =>
        (await repo.Service.GetChangesAsync(repo.Root, CancellationToken.None)).Files.Count;

    // A restored file is checked out again, so Git for Windows' core.autocrlf may give it CRLF line ends.
    private static string Read(GitTestRepo repo, string relative) =>
        File.ReadAllText(Path.Combine(repo.Root, relative)).ReplaceLineEndings("\n");

    [GitFact]
    public async Task Discard_Modified_StagedAndUnstaged_RestoresHead()
    {
        using var repo = await GitTestRepo.CreateAsync();
        repo.Write("lib/main.dart", "void main() { print('staged'); }\n");
        await repo.GitAsync("add", "lib/main.dart");
        repo.Write("lib/main.dart", "void main() { print('unstaged'); }\n");
        var file = await ChangeAsync(repo, "lib/main.dart");

        var result = await repo.Service.DiscardAsync(repo.Root, file, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal("void main() {}\n", Read(repo, "lib/main.dart"));
        Assert.Equal(0, await ChangedCountAsync(repo));
    }

    [GitFact]
    public async Task Discard_Deleted_BringsFileBack()
    {
        using var repo = await GitTestRepo.CreateAsync();
        File.Delete(Path.Combine(repo.Root, "pubspec.yaml"));
        var file = await ChangeAsync(repo, "pubspec.yaml");

        var result = await repo.Service.DiscardAsync(repo.Root, file, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal("name: app\n", Read(repo, "pubspec.yaml"));
        Assert.Equal(0, await ChangedCountAsync(repo));
    }

    [GitFact]
    public async Task Discard_StagedNewFile_RemovesIt()
    {
        using var repo = await GitTestRepo.CreateAsync();
        repo.Write("lib/new.dart", "// new\n");
        await repo.GitAsync("add", "lib/new.dart");
        var file = await ChangeAsync(repo, "lib/new.dart");
        Assert.Equal(GitChangeKind.Added, file.Kind);

        var result = await repo.Service.DiscardAsync(repo.Root, file, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.False(File.Exists(Path.Combine(repo.Root, "lib/new.dart")));
        Assert.Equal(0, await ChangedCountAsync(repo));
    }

    [GitFact]
    public async Task Discard_Renamed_RestoresOldName()
    {
        using var repo = await GitTestRepo.CreateAsync();
        await repo.GitAsync("mv", "lib/main.dart", "lib/app.dart");
        var file = await ChangeAsync(repo, "lib/app.dart");
        Assert.Equal(GitChangeKind.Renamed, file.Kind);

        var result = await repo.Service.DiscardAsync(repo.Root, file, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal("void main() {}\n", Read(repo, "lib/main.dart"));
        Assert.False(File.Exists(Path.Combine(repo.Root, "lib/app.dart")));
        Assert.Equal(0, await ChangedCountAsync(repo));
    }

    [GitFact]
    public async Task Discard_FromProjectSubfolder_UsesRepoRelativePath()
    {
        using var repo = await GitTestRepo.CreateAsync();
        repo.Write("lib/main.dart", "void main() { print('x'); }\n");
        var file = await ChangeAsync(repo, "lib/main.dart");

        var result = await repo.Service.DiscardAsync(Path.Combine(repo.Root, "lib"), file, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal("void main() {}\n", Read(repo, "lib/main.dart"));
    }

    [GitFact]
    public async Task Discard_Untracked_RefusedByGitService()
    {
        using var repo = await GitTestRepo.CreateAsync();
        repo.Write("notes.md", "draft\n");
        var file = await ChangeAsync(repo, "notes.md");

        var result = await repo.Service.DiscardAsync(repo.Root, file, CancellationToken.None);

        Assert.False(result.Success);
        Assert.True(File.Exists(Path.Combine(repo.Root, "notes.md")));
    }

    [GitFact]
    public async Task Discard_Conflicted_Refused()
    {
        using var repo = await GitTestRepo.CreateAsync();
        var file = new GitChangedFile("lib/main.dart", null, GitChangeKind.Conflicted, null, null, false);

        var result = await repo.Service.DiscardAsync(repo.Root, file, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal(GitService.ResolveConflictsFirst, result.Message);
    }

    [GitFact]
    public async Task Commit_MultiLineMessage_KeepsBodyWithoutCarriageReturns()
    {
        using var repo = await GitTestRepo.CreateAsync();
        repo.Write("lib/main.dart", "void main() { print('x'); }\n");

        var result = await repo.Service.CommitAsync(repo.Root, "feat: title\r\n\r\nBody line one.\r\nBody line two.", CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal("feat: title", await repo.GitAsync("log", "-1", "--format=%s"));
        var body = await repo.GitAsync("log", "-1", "--format=%b");
        Assert.Equal("Body line one.\nBody line two.", body);
        Assert.DoesNotContain('\r', await repo.GitAsync("log", "-1", "--format=%B"));
    }

    [GitFact]
    public async Task Commit_SingleLine_Unchanged()
    {
        using var repo = await GitTestRepo.CreateAsync();
        repo.Write("lib/main.dart", "void main() { print('x'); }\n");

        var result = await repo.Service.CommitAsync(repo.Root, "fix: one line", CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal("fix: one line", await repo.GitAsync("log", "-1", "--format=%B"));
    }
}
