namespace DevWinUI;

public sealed partial class NetworkGraphForce
{
    private void Start()
    {
        if (_running || !IsLoaded)
        {
            return;
        }

        _running = true;
        _accumulator = 0;
        _clock.Restart();
        CompositionTarget.Rendering += OnRendering;
    }

    private void Stop()
    {
        if (!_running)
        {
            return;
        }

        _running = false;
        _clock.Stop();
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnRendering(object? sender, object e)
    {
        _accumulator += Math.Min(_clock.Elapsed.TotalSeconds, 0.1);
        _clock.Restart();

        var steps = 0;
        while (_accumulator >= StepSeconds && steps++ < 4)
        {
            Step();
            _accumulator -= StepSeconds;
        }

        UpdatePositions();

        if (!_viewTouched && _dragNode == null)
        {
            ZoomToFit();
        }

        if (_alpha < AlphaMin && _dragNode == null)
        {
            Stop();
        }
    }

    private void Step()
    {
        _alpha *= AlphaDecay;

        if (_nodes.Count > BarnesHutThreshold)
        {
            ApplyRepulsionTree();
        }
        else
        {
            ApplyRepulsionExact();
        }

        var spring = Math.Clamp(SpringStrength, 0, MaxSpringStrength);

        foreach (var link in _links)
        {
            var dx = link.B.X - link.A.X;
            var dy = link.B.Y - link.A.Y;
            var d = Math.Max(Math.Sqrt(dx * dx + dy * dy), 0.01);
            var f = (d - LinkDistance) * spring * _alpha * Math.Max(link.Weight, 0.1);
            var fx = dx / d * f;
            var fy = dy / d * f;
            link.A.VX += fx;
            link.A.VY += fy;
            link.B.VX -= fx;
            link.B.VY -= fy;
        }

        var damping = Math.Clamp(Damping, 0, MaxDamping);

        foreach (var node in _nodes)
        {
            if (node.IsPinned)
            {
                node.VX = 0;
                node.VY = 0;
                continue;
            }

            node.VX -= node.X * CenterGravity * _alpha;
            node.VY -= node.Y * CenterGravity * _alpha;
            node.VX *= damping;
            node.VY *= damping;

            var speed = Math.Sqrt(node.VX * node.VX + node.VY * node.VY);
            if (speed > MaxSpeed)
            {
                node.VX *= MaxSpeed / speed;
                node.VY *= MaxSpeed / speed;
            }

            node.X += node.VX;
            node.Y += node.VY;
        }
    }

    private void ApplyRepulsionExact()
    {
        for (var i = 0; i < _nodes.Count; i++)
        {
            var a = _nodes[i];
            for (var j = i + 1; j < _nodes.Count; j++)
            {
                var b = _nodes[j];
                var dx = b.X - a.X;
                var dy = b.Y - a.Y;
                var d2 = Math.Max(dx * dx + dy * dy, 25);
                var d = Math.Sqrt(d2);
                var f = Repulsion / d2 * _alpha;
                var fx = dx / d * f;
                var fy = dy / d * f;
                a.VX -= fx;
                a.VY -= fy;
                b.VX += fx;
                b.VY += fy;
            }
        }
    }

    private void ApplyRepulsionTree()
    {
        var minX = double.MaxValue;
        var minY = double.MaxValue;
        var maxX = double.MinValue;
        var maxY = double.MinValue;

        foreach (var node in _nodes)
        {
            minX = Math.Min(minX, node.X);
            maxX = Math.Max(maxX, node.X);
            minY = Math.Min(minY, node.Y);
            maxY = Math.Max(maxY, node.Y);
        }

        _quadUsed = 0;
        var root = RentQuad(minX, minY, Math.Max(maxX - minX, maxY - minY) + 1);

        foreach (var node in _nodes)
        {
            Insert(root, node, 0);
        }

        foreach (var node in _nodes)
        {
            ApplyRepulsion(root, node);
        }
    }

    private QuadNode RentQuad(double x0, double y0, double size)
    {
        QuadNode node;

        if (_quadUsed < _quadPool.Count)
        {
            node = _quadPool[_quadUsed];
            node.Reset();
        }
        else
        {
            node = new QuadNode();
            _quadPool.Add(node);
        }

        _quadUsed++;
        node.X0 = x0;
        node.Y0 = y0;
        node.Size = size;
        return node;
    }

    private void Insert(QuadNode node, NetworkGraphNode body, int depth)
    {
        node.SumX += body.X;
        node.SumY += body.Y;
        node.Count++;

        if (node.Count == 1)
        {
            node.Body = body;
            return;
        }

        if (!node.HasChildren)
        {
            if (depth >= MaxTreeDepth)
            {
                return;
            }

            var existing = node.Body!;
            node.Body = null;
            PushDown(node, existing, depth);
        }

        PushDown(node, body, depth);
    }

    private void PushDown(QuadNode node, NetworkGraphNode body, int depth)
    {
        var half = node.Size / 2;
        var quadrant = (body.X >= node.X0 + half ? 1 : 0) + (body.Y >= node.Y0 + half ? 2 : 0);
        var child = node.Children[quadrant];

        if (child == null)
        {
            child = RentQuad(
                node.X0 + ((quadrant & 1) != 0 ? half : 0),
                node.Y0 + ((quadrant & 2) != 0 ? half : 0),
                half);
            node.Children[quadrant] = child;
        }

        node.HasChildren = true;
        Insert(child, body, depth + 1);
    }

    private void ApplyRepulsion(QuadNode node, NetworkGraphNode body)
    {
        if (node.Count == 0)
        {
            return;
        }

        var dx = node.SumX / node.Count - body.X;
        var dy = node.SumY / node.Count - body.Y;
        var d2 = dx * dx + dy * dy;

        if (!node.HasChildren)
        {
            if (node.Count == 1 && ReferenceEquals(node.Body, body))
            {
                return;
            }

            Repel(body, dx, dy, d2, node.Count);
            return;
        }

        if (node.Size * node.Size < BarnesHutTheta * BarnesHutTheta * d2)
        {
            Repel(body, dx, dy, d2, node.Count);
            return;
        }

        foreach (var child in node.Children)
        {
            if (child != null)
            {
                ApplyRepulsion(child, body);
            }
        }
    }

    private void Repel(NetworkGraphNode body, double dx, double dy, double d2, int mass)
    {
        d2 = Math.Max(d2, 25);
        var d = Math.Sqrt(d2);
        var f = Repulsion / d2 * _alpha * mass;
        body.VX -= dx / d * f;
        body.VY -= dy / d * f;
    }

    private void UpdatePositions()
    {
        if (_canvas == null)
        {
            return;
        }

        var cx = _canvas.ActualWidth / 2;
        var cy = _canvas.ActualHeight / 2;

        for (var i = 0; i < _links.Count && i < _edgeItems.Count; i++)
        {
            var link = _links[i];
            _edgeItems[i].SetPoints(cx + link.A.X, cy + link.A.Y, cx + link.B.X, cy + link.B.Y);
        }

        foreach (var pair in _nodeItems)
        {
            var node = pair.Key;
            var item = pair.Value;
            Canvas.SetLeft(item, cx + node.X - item.DesiredSize.Width / 2);
            Canvas.SetTop(item, cy + node.Y - node.Radius);
        }
    }
}
