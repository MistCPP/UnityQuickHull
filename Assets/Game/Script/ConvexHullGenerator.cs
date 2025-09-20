using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[ExecuteAlways]
public class ConvexHullGenerator : MonoBehaviour
{
    private IEnumerable<Vector3[]> _convexHullFaces;

    private List<Vector3> _vertices;

    private List<Vector3> _outPoints;

    private int _step = 0;

    private void OnEnable()
    {
        DebugCalculateConvexHull();
    }

    private void DebugCalculateConvexHull()
    {
        var meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null)
        {
            return;
        }

        _step = 0;
        _vertices = new List<Vector3>(meshFilter.sharedMesh.vertexCount);
        meshFilter.sharedMesh.GetVertices(_vertices);
    }

    private void OnGUI()
    {
        if (GUILayout.Button($"Next {_step}"))
        {
            (_convexHullFaces, _outPoints) = CalculateConvexHull.ConvexHull(_vertices, ++_step);
        }

        if (GUILayout.Button("Reset"))
        {
            _step = 0;
            (_convexHullFaces, _outPoints) = CalculateConvexHull.ConvexHull(_vertices, ++_step);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (_convexHullFaces == null)
        {
            return;
        }

        var backupMatrix = Handles.matrix;
        var backupColor = Handles.color;
        Handles.matrix = transform.localToWorldMatrix;
        foreach (var face in _convexHullFaces)
        {
            Handles.color = Color.yellow;
            Handles.DrawPolyLine(face);
            Handles.DrawLine(face[^1], face[0]);

            var avg = face[0] + face[1] + face[2];
            avg /= face.Length;
            var normal = Vector3.Cross(face[1] - face[0], face[2] - face[1]).normalized * .25f;
            Handles.color = Color.green;
            Handles.DrawLine(avg, avg + normal);
        }

        foreach (var point in _outPoints)
        {
            Gizmos.DrawCube(transform.localToWorldMatrix.MultiplyPoint3x4(point), Vector3.one * 0.05f);
        }

        Handles.matrix = backupMatrix;
        Handles.color = backupColor;
    }
}