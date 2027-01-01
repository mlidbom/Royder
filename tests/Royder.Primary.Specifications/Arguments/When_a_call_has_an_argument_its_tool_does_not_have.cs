using Compze.Must;
using Compze.xUnitBDD;
using Newtonsoft.Json.Linq;
using Royder.Primary.Specifications.Harness;

// ReSharper disable InconsistentNaming

namespace Royder.Primary.Specifications.Arguments;

/// <summary>
///   The primary refuses it for the tools that it answers itself, and for a call that it can't route. The Rider that a
///   call goes to refuses the others, by the tools build that serves them.
/// </summary>
public class When_a_call_has_an_argument_its_tool_does_not_have : APrimaryWithStandInRiders
{
   string TheSolution => GitRepositories.SolutionOf(Repositories.Named);

   public class of_warm_worktree : When_a_call_has_an_argument_its_tool_does_not_have
   {
      ToolAnswer _answer = null!;

      public override async ValueTask InitializeAsync()
      {
         await base.InitializeAsync();
         _answer = await Call("warm_worktree", new JObject { ["solutionPath"] = TheSolution, ["solutionName"] = TheSolution });
      }

      [XF] public void it_is_refused_with_the_argument_s_name_and_what_the_tool_takes() =>
         _answer.Must().Be(new ToolAnswer("warm_worktree has no argument 'solutionName'. It takes solutionPath.", IsError: true));

      [XF] public void the_private_Rider_opens_nothing_for_it() => PrivateRider.Opened.Must().BeEmpty();
   }

   public class of_close_worktree : When_a_call_has_an_argument_its_tool_does_not_have
   {
      ToolAnswer _answer = null!;

      public override async ValueTask InitializeAsync()
      {
         await base.InitializeAsync();
         await Call("warm_worktree", new JObject { ["solutionPath"] = TheSolution });
         _answer = await Call("close_worktree", new JObject { ["solutionPath"] = TheSolution, ["force"] = true });
      }

      [XF] public void it_is_refused_with_the_argument_s_name_and_what_the_tool_takes() =>
         _answer.Must().Be(new ToolAnswer("close_worktree has no argument 'force'. It takes solutionPath.", IsError: true));

      [XF] public void the_private_Rider_closes_nothing_for_it() => PrivateRider.Closed.Must().BeEmpty();
   }

   public class of_list_solutions : When_a_call_has_an_argument_its_tool_does_not_have
   {
      ToolAnswer _answer = null!;

      public override async ValueTask InitializeAsync()
      {
         await base.InitializeAsync();
         _answer = await Call("list_solutions", new JObject { ["query"] = "Shapes" });
      }

      [XF] public void it_is_refused_with_the_argument_s_name() => _answer.Must().Satisfy(it => it.IsError && it.Text.StartsWith("list_solutions has no argument 'query'.", StringComparison.Ordinal));
   }

   /// <summary>The caller learns only from the argument's name why its file named no checkout.</summary>
   public class a_misspelled_filePath_so_that_it_names_no_solution : When_a_call_has_an_argument_its_tool_does_not_have
   {
      ToolAnswer _answer = null!;

      public override async ValueTask InitializeAsync()
      {
         await base.InitializeAsync();
         _answer = await Call("find_usages", new JObject { ["file_path"] = GitRepositories.FileIn(Repositories.Named), ["line"] = 1, ["column"] = 1 });
      }

      [XF] public void it_is_refused_for_the_argument_and_then_for_naming_no_solution() =>
         _answer.Must().Be(new ToolAnswer("find_usages has no argument 'file_path'. It takes filePath, line, column, solutionName.\n"
                                        + "No solutions are currently open in Rider. An absolute filePath or .sln/.slnx solutionName opens its checkout, even with desktop Rider closed.", IsError: true));
   }

   /// <summary>Until 2027-01-01 it was answered "Can not convert Array to String.".</summary>
   public class a_list_for_its_solutionName : When_a_call_has_an_argument_its_tool_does_not_have
   {
      ToolAnswer _answer = null!;

      public override async ValueTask InitializeAsync()
      {
         await base.InitializeAsync();
         _answer = await Call("find_usages", new JObject { ["filePath"] = GitRepositories.FileIn(Repositories.Named), ["solutionName"] = new JArray(TheSolution) });
      }

      [XF] public void it_is_refused_by_the_argument_s_name() => _answer.Must().Satisfy(it => it.IsError && it.Text.StartsWith("find_usages: 'solutionName' must be a string, not [", StringComparison.Ordinal));
   }

   /// <summary>A Rider can serve a newer tools build than the pinned catalog's, whose tool takes more.</summary>
   public class that_only_the_pinned_catalog_s_build_lacks : When_a_call_has_an_argument_its_tool_does_not_have
   {
      ToolAnswer _answer = null!;

      public override async ValueTask InitializeAsync()
      {
         await base.InitializeAsync();
         var newer = ATool.WithASolutionSelector("find_usages", "As the desktop Riders define it.");
         newer["inputSchema"]!["properties"]!["nearest"] = new JObject { ["type"] = "boolean" };
         DesktopRiders.Tools = [newer];
         await DesktopRiders.Listen();
         _answer = await Call("find_usages", new JObject { ["nearest"] = true });
      }

      [XF] public void it_is_refused_only_for_naming_no_solution() => _answer.Must().Satisfy(it => it.IsError && it.Text.StartsWith("No solutions are currently open in Rider.", StringComparison.Ordinal));
   }
}
