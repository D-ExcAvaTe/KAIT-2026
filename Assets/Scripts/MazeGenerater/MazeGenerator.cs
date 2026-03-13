using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using Random = UnityEngine.Random;

public class MazeGenerator : MonoBehaviour
{
    [SerializeField] private GridSettingsSO m_gridSettings;

    private Node[] maze;

    [ContextMenu("Generate Maze")]
    private void GenerateMaze()
    {
        var core = new MazeGeneratorCore(new Vector2Int(m_gridSettings.Size.x, m_gridSettings.Size.y));
        maze = core.GenerateMaze();
    }

    private void OnDrawGizmos()
    {
        if (maze == null) return;
        if (maze.Length == 0) return;
        foreach (var node in maze)
        {
            if (node.IsWall) Gizmos.color = Color.red;
            else Gizmos.color = Color.white;
            
            Vector3 worldPos = GridHelper.GridToWorld(node.Position, m_gridSettings);
            Gizmos.DrawWireCube(worldPos, m_gridSettings.TileSize * Vector3.one * 0.9f);
        }
    }
}

public class MazeGeneratorCore
{
    private readonly Dictionary<Vector2Int, Node> m_nodes;
    private readonly Vector2Int m_size;

    public MazeGeneratorCore(Vector2Int gridSize)
    {
        m_size = gridSize;
        m_nodes = new Dictionary<Vector2Int, Node>();
        for (int x = 0; x < gridSize.x; x++)
        {
            for (int y = 0; y < gridSize.y; y++)
            {
                Vector2Int gridPosition = new Vector2Int(x, y);
                m_nodes.TryAdd(gridPosition, new Node(isWall: true, new int2(x, y)));
            }
        }
    }

    public Node[] GenerateMaze()
    {
        Vector2Int[] gridPositions = m_nodes.Keys.ToArray();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        Vector2Int randPos = gridPositions[Random.Range(0, gridPositions.Length)]; 
        
        DepthFirstSearch(queue, randPos);
        BreakHardBorder();
        
        return m_nodes.Values.ToArray();
    }

    private void BreakHardBorder()
    {
        Vector2Int[] borders = m_nodes.Keys.ToArray()
            .Where(pos => pos.x == 0 || pos.y == 0 || pos.x == m_size.x - 1 || pos.y == m_size.y - 1)
            .ToArray();

        void BreakWall(Vector2Int pos)
        {
            Node thisNode = m_nodes[pos];
            thisNode.IsWall = false;
            m_nodes[pos] = thisNode;
        }

        foreach (Vector2Int pos in borders)
        {
            if (pos.x == 0)
            {
                Vector2Int rightPos = pos + Vector2Int.right;
                if (m_nodes[rightPos].IsWall) continue;
                
                BreakWall(pos);
            }
            else if (pos.y == 0)
            {
                Vector2Int upPos = pos + Vector2Int.up;
                if (m_nodes[upPos].IsWall) continue;
                
                BreakWall(pos);
            }
            else if (pos.x == m_size.x - 1)
            {
                Vector2Int leftPos = pos + Vector2Int.left;
                if (m_nodes[leftPos].IsWall) continue;
                
                BreakWall(pos);
            }
            else if (pos.y == m_size.y - 1)
            {
                Vector2Int downPos = pos + Vector2Int.down;
                if (m_nodes[downPos].IsWall) continue;
                
                BreakWall(pos);
            }
        }
    }

    private void DepthFirstSearch(Queue<Vector2Int> queue, Vector2Int subject)
    {
        // 1. Push subject to queue
        queue.Enqueue(subject);
        
        // 2. Mark subject as visited
        m_nodes.TryGetValue(subject, out Node subjectNode);
        subjectNode.IsVisited = true;
        m_nodes[subject] = subjectNode;
        
        // 3.1 Get adjacent cells
        Vector2Int randNeighbor = FindNextCandidate(queue, subject);
        Vector2Int inBetweenPosition;
        if (randNeighbor.x != -1)
        {
            inBetweenPosition = GetInBetweenPosition(subject, randNeighbor);
        }
        else
        {
            // Done 
            return;
        }
        
        Node neighborNode = m_nodes[randNeighbor];
        Node inBetweenNode = m_nodes[inBetweenPosition];

        subjectNode.IsWall = false;
        neighborNode.IsWall = false;
        inBetweenNode.IsWall = false;

        m_nodes[subject] = subjectNode;
        m_nodes[inBetweenPosition] = inBetweenNode;
        m_nodes[randNeighbor] = neighborNode;

        DepthFirstSearch(queue, randNeighbor);
        

        Vector2Int FindNextCandidate(Queue<Vector2Int> queue, Vector2Int currSubject)
        {
            List<Vector2Int> neighbors = GetAdjacent(currSubject);
            Vector2Int[] unvisitedNeighbors = neighbors.Where(x => !m_nodes[x].IsVisited).ToArray();
            if (unvisitedNeighbors.Length == 0)
            {
                if (queue.Count > 0)
                {
                    return FindNextCandidate(queue, queue.Dequeue());
                }
                
                subject = currSubject;
                subjectNode = m_nodes[subject];
                return new Vector2Int(-1, -1);
            }

            subject = currSubject;
            subjectNode = m_nodes[subject];
            return unvisitedNeighbors[Random.Range(0, unvisitedNeighbors.Length)];;
        }
    }

    private Vector2Int GetInBetweenPosition(Vector2Int a, Vector2Int b)
    {
        int x = Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, 0.5f));
        int y = Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, 0.5f));
        Vector2Int gridPosition = new Vector2Int(x, y);
        
        if (m_nodes.ContainsKey(gridPosition)) return gridPosition; 
        throw new SystemException($"Grid position {gridPosition} is out of bounds");
    }

    private List<Vector2Int> GetAdjacent(Vector2Int gridPosition)
    {
        var adjacent = new Vector2Int[]
        {
            Vector2Int.up * 2,      // skipping walls position
            Vector2Int.down * 2,
            Vector2Int.left * 2,
            Vector2Int.right * 2
        };

        var result = new List<Vector2Int>();
        for(int i = 0; i < adjacent.Length; i++)
        {
            Vector2Int pos = gridPosition + adjacent[i];
            if (m_nodes.ContainsKey(pos))
            {
                result.Add(pos);
            }
        }

        return result;
    }
}

public struct Node
{
    public readonly bool IsGenerated;
    public bool IsWall;
    public bool IsVisited;
    public int2 Position;

    public Node(bool isWall, int2 position)
    {
        IsGenerated = true;
        IsVisited = false;
        IsWall = isWall;
        Position = position;
    }
}
