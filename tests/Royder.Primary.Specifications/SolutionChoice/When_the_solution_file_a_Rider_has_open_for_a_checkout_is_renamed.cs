using System.Diagnostics;
using Compze.Must;
using Compze.xUnitBDD;
using Newtonsoft.Json.Linq;
using Royder.Primary.Specifications.Harness;
using Royder.Primary.Specifications.Harness.StandIns;

// ReSharper disable InconsistentNaming

namespace Royder.Primary.Specifications.SolutionChoice;

/// <summary>
///   As when a checkout merges a branch that renames its solution file, while a Rider has the solution open. Until
///   2027-01-01 a call for the new solution was then told to pass the old one, and a call for the old one wasn't told
///   which solution the checkout has.
/// </summary>
public class When_the_solution_file_a_Rider_has_open_for_a_checkout_is_renamed : APrimaryWithStandInRiders
{
   protected override bool ChangesTheRepositories => true;

   string TheOldSolution => GitRepositories.SolutionOf(Repositories.Named);
   string TheNewSolution => Path.Combine(Repositories.Named, "Renamed.sln");

   void RenameTheSolutionFile() => File.Move(TheOldSolution, TheNewSolution);

   Task<ToolAnswer> CallNaming(string solution) =>
      Call("find_usages", new JObject { ["filePath"] = GitRepositories.FileIn(Repositories.Named), ["line"] = 1, ["column"] = 1, ["solutionName"] = solution });

   Task<ToolAnswer> Warm(string solution) => Call("warm_worktree", new JObject { ["solutionPath"] = solution });

   public class and_it_is_the_private_Rider_with_a_call_in_flight : When_the_solution_file_a_Rider_has_open_for_a_checkout_is_renamed
   {
      ToolAnswer _namingTheNewSolution = null!;
      ToolAnswer _namingNoSolution = null!;
      ToolAnswer _namingTheOldSolution = null!;
      ToolAnswer _namingTheNewSolutionSentAgain = null!;

      public override async ValueTask InitializeAsync()
      {
         await base.InitializeAsync();
         await Warm(TheOldSolution);
         var received = PrivateRider.HoldsItsAnswerTo("find_usages");
         var inFlight = CallNamingAFileIn(Repositories.Named);
         await received.WaitAsync(TimeSpan.FromSeconds(15));
         RenameTheSolutionFile();

         _namingTheNewSolution = await CallNaming(TheNewSolution);
         _namingNoSolution = await CallNamingAFileIn(Repositories.Named);
         _namingTheOldSolution = await CallNaming(TheOldSolution);

         PrivateRider.AnswersTheHeldCall("find_usages", "The answer to the call in flight.", isError: false);
         await inFlight;
         _namingTheNewSolutionSentAgain = await CallNamingTheNewSolutionUntilItIsNotRefused();
      }

      /// <summary>The answer to the call sent again and again, as its refusal says to: the last refusal, if it is still refused after 15 seconds.</summary>
      async Task<ToolAnswer> CallNamingTheNewSolutionUntilItIsNotRefused()
      {
         var waited = Stopwatch.StartNew();
         while(true)
         {
            var answer = await CallNaming(TheNewSolution);
            if(!answer.IsError || waited.Elapsed > TimeSpan.FromSeconds(15)) return answer;
            await Task.Delay(50);
         }
      }

      ToolAnswer RefusedUntilTheOldSolutionIsClosed =>
         new($"This worktree serves '{TheOldSolution}' in Royder's private Rider, but that file no longer exists. "
           + $"Royder closes it by itself once no call uses it: send the call for '{TheNewSolution}' again in a few seconds. "
           + $"If it is still refused after a minute, call close_worktree with solutionPath '{TheOldSolution}' first.", IsError: true);

      [XF] public void a_call_naming_the_new_solution_is_refused_saying_the_old_one_is_gone_and_to_send_it_again() =>
         _namingTheNewSolution.Must().Be(RefusedUntilTheOldSolutionIsClosed);

      [XF] public void so_is_a_call_naming_a_file_and_no_solution() => _namingNoSolution.Must().Be(RefusedUntilTheOldSolutionIsClosed);

      [XF] public void a_call_naming_the_old_solution_is_refused_saying_it_does_not_exist_and_which_one_the_checkout_has() =>
         _namingTheOldSolution.Must().Be(new ToolAnswer($"'{TheOldSolution}' doesn't exist. Worktree '{Repositories.Named}' contains: {TheNewSolution}", IsError: true));

      [XF] public void the_old_solution_is_closed_once_discarding_its_private_settings() =>
         PrivateRider.Closed.Must().SequenceEqual([new StandInPrivateRider.Closing(TheOldSolution, Discarded: true)]);

      [XF] public void a_call_naming_the_new_solution_sent_again_is_answered_within_seconds_of_the_call_in_flight() =>
         _namingTheNewSolutionSentAgain.Must().Be(new ToolAnswer($"The private Rider answered find_usages for {TheNewSolution}", IsError: false));
   }

   public class and_it_is_the_private_Rider_still_opening_it : When_the_solution_file_a_Rider_has_open_for_a_checkout_is_renamed
   {
      ToolAnswer _namingTheNewSolution = null!;

      public override async ValueTask InitializeAsync()
      {
         await base.InitializeAsync();
         var letTheOpensProceed = PrivateRider.HoldTheOpens();
         var warming = Warm(TheOldSolution);
         await Until(() => PrivateRider.Opened.Length > 0, "the private Rider to begin opening the solution");
         RenameTheSolutionFile();
         _namingTheNewSolution = await CallNaming(TheNewSolution);
         letTheOpensProceed();
         await warming;
         await Until(() => !PrivateRider.Running, "the project of the old solution to close, and the private Rider to stop");
      }

      [XF] public void a_call_naming_the_new_solution_is_refused_saying_the_old_one_is_gone_and_to_close_it_first() =>
         _namingTheNewSolution.Must().Be(new ToolAnswer($"This worktree is opening '{TheOldSolution}' in Royder's private Rider, but that file no longer exists. "
                                                      + $"To open '{TheNewSolution}', call close_worktree with solutionPath '{TheOldSolution}' first.", IsError: true));

      [XF] public void the_old_solution_is_closed_as_soon_as_it_is_open_without_waiting_for_the_idle_time() =>
         PrivateRider.Closed.Must().SequenceEqual([new StandInPrivateRider.Closing(TheOldSolution, Discarded: true)]);
   }

   public class and_it_is_a_desktop_Rider : When_the_solution_file_a_Rider_has_open_for_a_checkout_is_renamed
   {
      ToolAnswer _namingTheNewSolution = null!;
      ToolAnswer _warmingTheNewSolution = null!;

      public override async ValueTask InitializeAsync()
      {
         await base.InitializeAsync();
         await DesktopRiders.Opens(TheOldSolution);
         RenameTheSolutionFile();
         _namingTheNewSolution = await CallNaming(TheNewSolution);
         _warmingTheNewSolution = await Warm(TheNewSolution);
      }

      ToolAnswer RefusedUntilTheUserClosesTheOldSolution =>
         new($"An ordinary Rider has '{TheOldSolution}' open, but that file no longer exists. Only the user can close it there: ask them to. "
           + $"Until then, Royder opens no other solution of {Repositories.Named}.", IsError: true);

      [XF] public void a_call_naming_the_new_solution_is_refused_saying_the_old_one_is_gone_and_to_ask_the_user_to_close_it() =>
         _namingTheNewSolution.Must().Be(RefusedUntilTheUserClosesTheOldSolution);

      [XF] public void so_is_warm_worktree_for_the_new_solution() => _warmingTheNewSolution.Must().Be(RefusedUntilTheUserClosesTheOldSolution);

      [XF] public void the_private_Rider_opens_nothing() => PrivateRider.Opened.Must().BeEmpty();
   }
}
