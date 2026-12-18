using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.IO;

public class MapEditor : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Texture2D _pixel;
    private FontSystem _fontSystem;

    // camera
    private Vector2 _camPos = Vector2.Zero;
    private float _camZoom = 1f;

    // gui
    private readonly List<GuiButton> _buttons = new();

    // actions
    private ToolAction currentAction = null;
    private readonly List<Object> objects = new();

    private KeyboardState _prevKey;
    private MouseState _prevMouse;

    public MapEditor()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
    }

    protected override void Initialize()
    {
        _graphics.PreferredBackBufferWidth = 1280;
        _graphics.PreferredBackBufferHeight = 720;
        _graphics.ApplyChanges();

        InitGui();
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });

        _fontSystem = new FontSystem();
        _fontSystem.AddFont(File.ReadAllBytes(@"C:\Windows\Fonts\arial.ttf"));
    }

    protected override void UnloadContent()
    {
        _pixel?.Dispose();
        base.UnloadContent();
    }

    private void InitGui()
    {
        _buttons.Clear();

        AddButton("Reset Cam", new Rectangle(12, 12, 110, 32), Color.SteelBlue, () =>
        {
            _camPos = Vector2.Zero;
            _camZoom = 1f;
        });

        AddButton("Place Road", new Rectangle(130, 12, 110, 32), Color.Gray, () =>
        {
            currentActionClicks = 0;
            currentAction = new PlaceRoad(10, this);
        });

        AddButton("10", new Rectangle(250, 12, 125, 32), Color.Gray, () =>
        {
            currentActionClicks = 0;
            currentAction = new PlaceRoad(20, this);
        });

        AddButton("20", new Rectangle(250, 12, 125, 32), Color.Gray, () =>
        {
            currentActionClicks = 0;
            currentAction = new PlaceRoad(20, this);
        });

        AddButton("44", new Rectangle(250, 12, 125, 32), Color.Gray, () =>
        {
            currentActionClicks = 0;
            currentAction = new PlaceRoad(20, this);
        });

        AddButton("+ Bod [N]", new Rectangle(383, 12, 105, 32), Color.DarkSeaGreen, () =>
        {
            if (currentAction is PlaceRoad roadTool)
                roadTool.AddControlPoint();
        });
    }

    private void AddButton(string text, Rectangle bounds, Color color, Action onClick)
    {
        _buttons.Add(new GuiButton
        {
            Text = text,
            Bounds = bounds,
            Color = color,
            OnClick = onClick
        });
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        var key = Keyboard.GetState();
        var mouse = Mouse.GetState();

        bool leftPressed = mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;
        bool leftReleased = mouse.LeftButton == ButtonState.Released && _prevMouse.LeftButton == ButtonState.Pressed;
        bool rightClicked = mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released;
        bool nPressed = key.IsKeyDown(Keys.N) && !_prevKey.IsKeyDown(Keys.N);

        bool guiHit = false;

        if (nPressed && currentAction is PlaceRoad road)
            road.AddControlPoint();

        if (leftPressed)
        {
            foreach (var btn in _buttons)
            {
                if (btn.Bounds.Contains(mouse.Position))
                {
                    btn.OnClick?.Invoke();
                    guiHit = true;
                    break;
                }
            }

            if (!guiHit && currentAction != null)
            {
                Point pos = GetMousePointToWorld(mouse.Position);
                UseAction(pos);
            }
        }

        if (currentAction != null)
        {
            Point worldMouse = GetMousePointToWorld(mouse.Position);
            currentAction.UpdateInput(worldMouse, mouse.LeftButton == ButtonState.Pressed, leftReleased);
        }

        if (rightClicked && currentAction != null)
        {
            currentAction.End();
        }

        if (!guiHit)
        {
            UpdateCamera(key, mouse, dt);
        }

        _prevKey = key;
        _prevMouse = mouse;
        base.Update(gameTime);
    }

    private int currentActionClicks;

    private void UseAction(Point pos)
    {
        if (currentActionClicks == 0)
            currentAction.Start(pos, this);
        else
            currentAction.Place(pos);

        currentActionClicks++;
    }

    private void UpdateCamera(KeyboardState key, MouseState mouse, float dt)
    {
        float speed = 600f / _camZoom;
        Vector2 move = Vector2.Zero;

        if (key.IsKeyDown(Keys.W) || key.IsKeyDown(Keys.Up)) move.Y -= 1;
        if (key.IsKeyDown(Keys.S) || key.IsKeyDown(Keys.Down)) move.Y += 1;
        if (key.IsKeyDown(Keys.A) || key.IsKeyDown(Keys.Left)) move.X -= 1;
        if (key.IsKeyDown(Keys.D) || key.IsKeyDown(Keys.Right)) move.X += 1;

        if (move != Vector2.Zero)
        {
            move.Normalize();
            _camPos += move * speed * dt;
        }

        if (mouse.MiddleButton == ButtonState.Pressed && _prevMouse.MiddleButton == ButtonState.Pressed)
        {
            Vector2 delta = (mouse.Position - _prevMouse.Position).ToVector2();
            _camPos -= delta / _camZoom;
        }

        int wheel = mouse.ScrollWheelValue - _prevMouse.ScrollWheelValue;
        if (wheel != 0)
        {
            float oldZoom = _camZoom;
            _camZoom = Math.Clamp(_camZoom + Math.Sign(wheel) * 0.1f, 0.25f, 3f);

            Vector2 screenMouse = mouse.Position.ToVector2();
            _camPos += ScreenToWorld(screenMouse, oldZoom) - ScreenToWorld(screenMouse, _camZoom);
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(75, 118, 72));

        _spriteBatch.Begin(transformMatrix: GetCameraMatrix());
        DrawGrid(128, 3000);

        foreach (Object obj in objects)
        {
            obj.Draw(_spriteBatch, _pixel);
        }

        currentAction?.Draw(_spriteBatch, _pixel);
        _spriteBatch.End();

        var mousePos = Mouse.GetState().Position;
        _spriteBatch.Begin();
        foreach (var btn in _buttons)
        {
            btn.Draw(_spriteBatch, _fontSystem, _pixel, mousePos);
        }
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    private void DrawGrid(int step, int halfSize)
    {
        Color lineCol = Color.White * 0.1f;
        for (int x = -halfSize; x <= halfSize; x += step)
            _spriteBatch.Draw(_pixel, new Rectangle(x, -halfSize, 1, halfSize * 2), lineCol);
        for (int y = -halfSize; y <= halfSize; y += step)
            _spriteBatch.Draw(_pixel, new Rectangle(-halfSize, y, halfSize * 2, 1), lineCol);
    }

    private Matrix GetCameraMatrix()
    {
        return Matrix.CreateTranslation(new Vector3(-_camPos, 0f)) *
               Matrix.CreateScale(_camZoom, _camZoom, 1f) *
               Matrix.CreateTranslation(new Vector3(GraphicsDevice.Viewport.Width * 0.5f, GraphicsDevice.Viewport.Height * 0.5f, 0f));
    }

    private Point GetMousePointToWorld(Point mousePos)
    {
        Vector2 temp = ScreenToWorld(mousePos.ToVector2(), _camZoom);
        return temp.ToPoint();
    }

    private Vector2 ScreenToWorld(Vector2 screenPos, float? zoomOverride = null)
    {
        float z = zoomOverride ?? _camZoom;
        Matrix mat = Matrix.CreateTranslation(new Vector3(-_camPos, 0f)) *
                     Matrix.CreateScale(z, z, 1f) *
                     Matrix.CreateTranslation(new Vector3(GraphicsDevice.Viewport.Width * 0.5f, GraphicsDevice.Viewport.Height * 0.5f, 0f));
        return Vector2.Transform(screenPos, Matrix.Invert(mat));
    }

    private class ToolAction
    {
        public virtual void Start(Point startPos, MapEditor mp) { }
        public virtual void Place(Point placePos) { }
        public virtual void UpdateInput(Point worldMouse, bool leftDown, bool leftReleased) { }
        public virtual void End() { }
        public virtual void Update() { }
        public virtual void Draw(SpriteBatch sb, Texture2D pixel) { }
    }

    private sealed class PlaceRoad : ToolAction
    {
        private readonly List<Vector2> controlPoints = new();
        private readonly List<Rectangle> rects = new();

        private Rectangle mouseRect;

        private readonly int width;
        private readonly float segmentSpacing = 8f;
        private int draggedIndex = -1;
        private bool hasEndPoint = false;

        private float snapDist = 5f;
        private Vector2 snapVector = Vector2.Zero;
        private bool hasSnap = false;

        private readonly MapEditor mapEditor;

        public PlaceRoad(int w, MapEditor mp)
        {
            width = w;
            mapEditor = mp;
        }

        public override void Start(Point startPos, MapEditor mp)
        {
            controlPoints.Clear();
            rects.Clear();
            draggedIndex = -1;
            hasEndPoint = false;

            Vector2 start = hasSnap ? snapVector : startPos.ToVector2();
            controlPoints.Add(start);
            RebuildCurve();
        }

        public override void Place(Point placePos)
        {
            Vector2 pos = placePos.ToVector2();

            if (hasEndPoint)
            {
                draggedIndex = FindHandleAt(pos, 18f);
                return;
            }

            Vector2 end = hasSnap ? snapVector : pos;
            Vector2 start = controlPoints[0];
            Vector2 mid = (start + end) * 0.5f;

            controlPoints.Add(mid);
            controlPoints.Add(end);
            hasEndPoint = true;

            RebuildCurve();
        }

        public override void UpdateInput(Point worldMouse, bool leftDown, bool leftReleased)
        {
            Vector2 mouse = worldMouse.ToVector2();
            mouseRect = new Rectangle(worldMouse - new Point(5, 5), new Point(10, 10));

            bool draggingMiddle = draggedIndex > 0 && draggedIndex < controlPoints.Count - 1;
            if (!draggingMiddle)
            {
                UpdateSnap(mouse);
            }
            else
            {
                hasSnap = false;
            }

            if (leftDown && draggedIndex == -1 && hasEndPoint)
            {
                draggedIndex = FindHandleAt(mouse, 18f);
            }

            if (draggedIndex != -1 && leftDown)
            {
                int lastIndex = controlPoints.Count - 1;
                bool isEndpoint = draggedIndex == 0 || draggedIndex == lastIndex;

                controlPoints[draggedIndex] = (isEndpoint && hasSnap) ? snapVector : mouse;
                RebuildCurve();
            }

            if (leftReleased)
            {
                draggedIndex = -1;
            }
        }

        private void UpdateSnap(Vector2 mouse)
        {
            Vector2? nearestRoadPoint = null;
            float nearestDist = snapDist;

            foreach (Object obj in mapEditor.objects)
            {
                if (obj is Road rd)
                {
                    foreach (Rectangle rec in rd.rects)
                    {
                        Vector2 center = rec.Center.ToVector2();
                        float dist = Vector2.Distance(center, mouse);

                        if (dist < nearestDist)
                        {
                            nearestDist = dist;
                            nearestRoadPoint = center;
                        }
                    }
                }
            }

            if (nearestRoadPoint.HasValue)
            {
                snapVector = nearestRoadPoint.Value;
                hasSnap = true;
                mouseRect = new Rectangle(snapVector.ToPoint() - new Point(5, 5), new Point(10, 10));
            }
            else
            {
                hasSnap = false;
            }
        }

        public void AddControlPoint()
        {
            if (controlPoints.Count < 2)
                return;

            int insertIndex = controlPoints.Count - 1;
            Vector2 newPt = (controlPoints[insertIndex - 1] + controlPoints[insertIndex]) * 0.5f;
            controlPoints.Insert(insertIndex, newPt);
            RebuildCurve();
        }

        private int FindHandleAt(Vector2 pos, float radius)
        {
            float rSq = radius * radius;
            for (int i = 0; i < controlPoints.Count; i++)
            {
                if (Vector2.DistanceSquared(controlPoints[i], pos) <= rSq)
                    return i;
            }
            return -1;
        }

        private void RebuildCurve()
        {
            rects.Clear();
            if (controlPoints.Count == 0)
                return;

            Point halfSize = new Point(width / 2, width / 2);
            Point fullSize = new Point(width, width);

            if (controlPoints.Count == 1)
            {
                rects.Add(new Rectangle(controlPoints[0].ToPoint() - halfSize, fullSize));
                return;
            }

            List<Vector2> sampled = new();
            for (int i = 0; i < controlPoints.Count - 1; i++)
            {
                Vector2 p0 = i == 0 ? controlPoints[i] : controlPoints[i - 1];
                Vector2 p1 = controlPoints[i];
                Vector2 p2 = controlPoints[i + 1];
                Vector2 p3 = i + 2 < controlPoints.Count ? controlPoints[i + 2] : controlPoints[i + 1];

                float approxLength = Vector2.Distance(p0, p1) + Vector2.Distance(p1, p2) + Vector2.Distance(p2, p3);

                float segLen = Vector2.Distance(p1, p2);
                int steps = Math.Clamp((int)(approxLength / Math.Max(4f, segmentSpacing)), 6, 500);

                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    sampled.Add(Vector2.CatmullRom(p0, p1, p2, p3, t));
                }
            }
            sampled.Add(controlPoints[^1]);

            foreach (Vector2 pt in sampled)
            {
                rects.Add(new Rectangle(pt.ToPoint() - halfSize, fullSize));
            }
        }

        public override void End()
        {
            if (rects.Count > 0)
                mapEditor.objects.Add(new Road(rects));

            mapEditor.currentActionClicks = 0;
            mapEditor.currentAction = new PlaceRoad(width, mapEditor);
        }

        public override void Draw(SpriteBatch sb, Texture2D pixel)
        {
            sb.Draw(pixel, mouseRect, Color.Cyan);

            foreach (Rectangle rect in rects)
                sb.Draw(pixel, rect, Color.Gray);

            int handleSize = Math.Max(12, width);
            for (int i = 0; i < controlPoints.Count; i++)
            {
                Point p = controlPoints[i].ToPoint();
                Rectangle handle = new Rectangle(p.X - handleSize / 2, p.Y - handleSize / 2, handleSize, handleSize);

                Color col = i == 0 ? Color.LimeGreen
                          : i == controlPoints.Count - 1 && hasEndPoint ? Color.OrangeRed
                          : Color.Black;
                sb.Draw(pixel, handle, col);
            }
        }
    }

    private class Object
    {
        public virtual void Draw(SpriteBatch sb, Texture2D pixel) { }
    }

    private sealed class Road : Object
    {
        public readonly List<Rectangle> rects;

        public Road(List<Rectangle> r)
        {
            rects = new List<Rectangle>(r);
        }

        public override void Draw(SpriteBatch sb, Texture2D pixel)
        {
            foreach (Rectangle rect in rects)
                sb.Draw(pixel, rect, Color.Gray);
        }
    }

    private sealed class GuiButton
    {
        public string Text;
        public Rectangle Bounds;
        public Color Color;
        public Action OnClick;

        public void Draw(SpriteBatch sb, FontSystem _fontSystem, Texture2D pixel, Point mousePos)
        {
            bool hover = Bounds.Contains(mousePos);
            Color bg = hover ? Color.Lerp(Color, Color.White, 0.2f) : Color;
            var font = _fontSystem.GetFont(16);

            sb.Draw(pixel, Bounds, bg);
            sb.Draw(pixel, new Rectangle(Bounds.X, Bounds.Y, Bounds.Width, 2), Color.White * 0.4f);
            sb.Draw(pixel, new Rectangle(Bounds.X, Bounds.Bottom - 2, Bounds.Width, 2), Color.Black * 0.4f);
            sb.DrawString(font, Text, new Vector2(Bounds.X + 8, Bounds.Y + 6), Color.Black);
        }
    }
}