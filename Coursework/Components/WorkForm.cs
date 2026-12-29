using Gradebook;
using Microsoft.AspNetCore.Components;

namespace Coursework.Components;

public class WorkForm : ComponentBase
{
    protected bool Busy;
    protected string Message = "";
    protected async Task Run(Func<Task> action, string success="")
    {
        if (Busy) return;
        Busy=true;
        Message="";
        try { await action(); Message=success; }
        catch (Rule e) { Message=e.Message; }
        catch (Exception) { Message="Operation failed. Check access and try again."; }
        finally { Busy=false; }
    }
}
