using Microsoft.AspNetCore.Mvc;

public class ToolNodeViewComponent : ViewComponent
{
    public IViewComponentResult Invoke(ToolNodeViewModel model)
    {
        return View("Default",model);
    }
}