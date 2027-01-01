using System.Net.Sockets;
using Royder;
using Newtonsoft.Json.Linq;
using Royder.Primary.Worktrees;
using Royder.Tools.InputSchemas;
using Compze.Threading.Tasks;

namespace Royder.Primary.Transport;

/// <summary>
///   The tools the primary lists: those ordinary Rider and the private Rider serve now, the pinned catalog's for a cold
///   start, and explicit worktree lifecycle operations.
/// </summary>
/// <remarks>
///   The Riders' own lists come first, since the pinned catalog was captured from the package's build, and they serve
///   the newest build deployed since.
/// </remarks>
sealed class PrimaryToolCatalog(ToolCatalog pinned, OrdinaryRiders ordinary, ManagedWorktrees worktrees)
{
   readonly ToolCatalog _pinned = pinned;
   readonly OrdinaryRiders _ordinary = ordinary;
   readonly ManagedWorktrees _worktrees = worktrees;

   public const string Warm = "warm_worktree";
   public const string Close = "close_worktree";
   public const string ListSolutions = "list_solutions";
   public const string OpenOnDemand = "An absolute filePath or .sln/.slnx solutionName opens its checkout, even with desktop Rider closed.";
   public const string Instructions = McpInstructions.Purpose + " " + OpenOnDemand;

   const string SolutionName = "Full .sln/.slnx path to open a trusted checkout on demand, or an open solution's name or unique path segment. "
                             + "Omit when file paths identify the target or it is the only open solution.";

   /// <summary>
   ///   The tools the primary lists now: one tool of each name, as the desktop Riders define it, else the private Rider,
   ///   else the pinned catalog, and the worktree lifecycle operations. Every solution selector, a tool's
   ///   <c>solutionName</c>, is described as the primary selects a solution.
   /// </summary>
   public async Task<JArray> Listed(CancellationToken cancel)
   {
      var desktop = await _ordinary.Tools(cancel).caf() ?? [];
      var managed = await ManagedTools(cancel).caf() ?? [];
      var tools = desktop.Concat(managed).Concat(_pinned.Tools).OfType<JObject>().DistinctBy(it => (string?)it["name"]);
      // One sequence: JArray(tools, warm, close) inserted warm and close after the first tool, counting tools as one place.
      var listed = new JArray(tools.Append(WarmTool).Append(CloseTool));
      listed.OfType<JObject>().Single(it => (string?)it["name"] == ListSolutions)["description"] =
         "List currently open solutions. " + OpenOnDemand;
      foreach(var tool in listed.OfType<JObject>())
         if(tool.SelectToken("inputSchema.properties.solutionName") is JObject selector)
            selector["description"] = SolutionName;
      return listed;
   }

   /// <summary>Whether a call to <paramref name="tool"/> can be served: the pinned catalog has it, or a Rider lists it now.</summary>
   public async Task<bool> Provides(string tool, CancellationToken cancel) =>
      _pinned.Provides(tool) || (await Listed(cancel).caf()).OfType<JObject>().Any(it => (string?)it["name"] == tool);

   /// <summary>The definition of <paramref name="tool"/>: the pinned catalog's, or else the one a Rider lists now.</summary>
   public async Task<JObject?> Definition(string tool, CancellationToken cancel) =>
      _pinned.Definition(tool) ?? await ListedDefinition(tool, cancel).caf();

   /// <summary>
   ///   Why a call of <paramref name="tool"/> that reaches no Rider is refused for its <paramref name="arguments"/>, if the
   ///   tool doesn't have them all: as a Rider lists the tool now, whose build can take more than the pinned catalog's.
   /// </summary>
   public async Task<string?> GetValidationError(string tool, JObject arguments, CancellationToken cancel) =>
      GetValidationError(tool, await ListedDefinition(tool, cancel).caf(), arguments);

   /// <summary>
   ///   Why a call of <paramref name="tool"/> is refused for its <paramref name="arguments"/>, if it is one that the primary
   ///   answers itself. The Riders check those of their own.
   /// </summary>
   public string? GetValidationErrorOfOwnTool(string tool, JObject arguments) =>
      GetValidationError(tool, OwnDefinition(tool), arguments);

   static string? GetValidationError(string tool, JObject? definition, JObject arguments) =>
      new ToolInputSchema(tool, definition?["inputSchema"] as JObject).GetValidationError(arguments);

   /// <summary>The definition of <paramref name="tool"/>, if it is one that the primary answers itself.</summary>
   JObject? OwnDefinition(string tool) =>
      tool switch
      {
         Warm          => WarmTool,
         Close         => CloseTool,
         ListSolutions => _pinned.Definition(ListSolutions),
         _             => null
      };

   async Task<JObject?> ListedDefinition(string tool, CancellationToken cancel) =>
      (await Listed(cancel).caf()).OfType<JObject>().FirstOrDefault(it => (string?)it["name"] == tool);

   /// <summary>The private Rider's tools, while it has a managed worktree open: as the first of their backends that answers lists them.</summary>
   async Task<JArray?> ManagedTools(CancellationToken cancel)
   {
      foreach(var backend in _worktrees.Open.Select(it => it.Backend).OfType<RiderEndpoint>())
         try { return await backend.Catalog(cancel).caf(); }
         catch(HttpRequestException ex) when(ex.GetBaseException() is SocketException { SocketErrorCode: SocketError.ConnectionRefused }) { } // It closed since.
      return null;
   }

   static JObject WarmTool =>
      ManagementTool(Warm, "Optionally open a trusted checkout ahead of the first analysis call. Pass its absolute solution filename and wait for readiness.");

   static JObject CloseTool =>
      ManagementTool(Close, "Close the managed Rider project. Answers Closed once its backend and workers exited, or Still closing: call again to wait on. The worktree stays on disk.");

   static JObject ManagementTool(string name, string description) => new()
   {
      ["name"] = name, ["description"] = description,
      ["inputSchema"] = new JObject { ["type"] = "object", ["properties"] = new JObject
         { ["solutionPath"] = new JObject { ["type"] = "string", ["description"] = "Absolute path to the worktree's .sln or .slnx." } },
         ["required"] = new JArray("solutionPath") },
      ["annotations"] = new JObject { ["readOnlyHint"] = false, ["destructiveHint"] = false, ["idempotentHint"] = true, ["openWorldHint"] = false }
   };
}
