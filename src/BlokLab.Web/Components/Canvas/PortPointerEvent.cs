using BlokLab.Engine.Diagrams;
using Microsoft.AspNetCore.Components.Web;

namespace BlokLab.Web.Components.Canvas;

/// <summary>Pointer-down data for starting a wire from an element port.</summary>
/// <param name="Port">The port where dragging began.</param>
/// <param name="Pointer">Pointer event coordinates and id.</param>
public sealed record PortPointerEvent(PortRef Port, PointerEventArgs Pointer);
