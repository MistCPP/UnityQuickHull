using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 1、初始化基本的四面体作为凸包的起点
/// 2、每个现存的面都会将空间切割为两个空间，其中一个空间会包含当前的凸包，于是为这个面记录每个不在凸包所在空间的点，构成一个面的外部点集
/// 3、从这些面中找一个外部点集到自己距离最远的点
/// 4、使用这个点扩展新的面，直到没有面可以扩展
/// </summary>
public static class CalculateConvexHull
{
    //=>点集全集
    private static readonly HashSet<ConvexHullPoint> PointSet = new();

    //=>最后生成凸包后的面集
    private static readonly HashSet<ConvexHullFace> FaceSet = new();

    //=>面的外部点集
    private static readonly Dictionary<ConvexHullFace, HashSet<ConvexHullPoint>> FaceOutSet = new();

    //=>点的外部面集
    private static readonly Dictionary<ConvexHullPoint, HashSet<ConvexHullFace>> PointSetOut = new();

    #region 循环中的中间数据结构

    //=>共享某条边的两个面
    private static readonly Dictionary<string, HashSet<ConvexHullFace>> EdgeFaceDic = new();

    //=>每次新生成的面的字典
    private static readonly Dictionary<string, ConvexHullFace> NewFaceKeyDic = new();

    //=>每次生成的有效面
    private static readonly HashSet<ConvexHullFace> NewFaces = new();

    //=>帮助类容器，外部点集
    private static readonly HashSet<ConvexHullPoint> PointsOutMerge = new();

    //=>当前极值点的外部面集
    private static readonly HashSet<ConvexHullFace> FacesOut = new();

    #endregion

    //=>凸包顶点的定义
    private class ConvexHullPoint
    {
        //=>顶点坐标
        public Vector3 Position;

        //=>顶点索引当做ID使用
        public int Index;
    }

    //=>凸包面的定义
    private class ConvexHullFace
    {
        //=>顺时针排布的顶点坐标
        public List<ConvexHullPoint> Points;

        //=>距离最远的外部极值点
        public ConvexHullPoint MaxDistancePoint;

        //=>到极值点的距离
        public float DistanceFromLimitPoint;
    }

    //=>为ObjectSpace空间点集生成凸包
    public static (List<Vector3[]>, List<Vector3>) ConvexHull(List<Vector3> verticesList, int maxStep = 64)
    {
        //=>计算凸包
        _CommonCalculatePart(verticesList, maxStep);

        //=>当前凸包的面集和存在外部面集的点集
        var (faces, points) = (FaceSet.Select(f => f.Points.Select(p => p.Position).ToArray()).ToList(),
            PointSetOut.Select(p => p.Key.Position).ToList());

        //=>清理数据容器
        _ClearContainer();
        return (faces, points);
    }

    //=>按Mesh组织顶点的方式（暂时没有这方面需要
    public static List<Vector3> ConvexHullMesh(List<Vector3> verticesList, int maxStep = 64)
    {
        //=>计算凸包
        _CommonCalculatePart(verticesList, maxStep);

        //=>todo:组织顶点，存在公用顶点的情况，要处理这些情况
        var result = new List<Vector3>(FaceSet.Count);
        foreach (var face in FaceSet)
        {
        }

        //=>清理数据容器
        _ClearContainer();

        return null;
    }

    //=>显示用
    public static List<Vector3[]> DebugConvexHullPloy(List<Vector3> verticesList, int maxStep = 64)
    {
        //=>计算凸包
        _CommonCalculatePart(verticesList, maxStep);

        //=>取出结果
        var result = FaceSet.Select(f => f.Points.Select(p => p.Position).ToArray()).ToList();

        //=>清理数据容器
        _ClearContainer();

        return result;
    }

    private static void _ClearContainer()
    {
        PointSet.Clear();
        FaceSet.Clear();
        FaceOutSet.Clear();
        PointSetOut.Clear();

        EdgeFaceDic.Clear();
        NewFaceKeyDic.Clear();
        NewFaces.Clear();
        PointsOutMerge.Clear();
        FacesOut.Clear();
    }

    //=>公共计算模块，计算结果体现在点集PointSet，和面集FaceSet里
    private static void _CommonCalculatePart(IList<Vector3> verticesList, int maxStep = 64)
    {
        _ClearContainer();
        //=>取Y轴最大和最小值 + X轴最大值 + Z轴最大值构成初始的四面体
        var top = Vector3.up * float.MinValue;
        var bottom = Vector3.down * float.MaxValue;
        var bottomRight = Vector3.right * float.MinValue;
        var bottomBack = Vector3.forward * float.MinValue;
        ConvexHullPoint topPoint = null;
        ConvexHullPoint bottomPoint = null;
        ConvexHullPoint bottomRightPoint = null;
        ConvexHullPoint bottomBackPoint = null;

        //=>初始化凸包点信息，并选出四个极值点
        for (var i = 0; i < verticesList.Count; i++)
        {
            var vertices = verticesList[i];
            var point = new ConvexHullPoint { Position = vertices, Index = i };
            PointSet.Add(point);

            if (topPoint == null || top.y < vertices.y)
            {
                topPoint = point;
                top.y = vertices.y;
            }

            if (bottomPoint == null || bottom.y > vertices.y)
            {
                bottomPoint = point;
                bottom.y = vertices.y;
            }

            if (bottomRightPoint == null || bottomRight.x > vertices.x)
            {
                bottomRightPoint = point;
                bottomRight.x = vertices.x;
            }

            if (bottomBackPoint == null || bottomBack.z > vertices.z)
            {
                bottomBackPoint = point;
                bottomBack.z = vertices.z;
            }
        }

        //=>将极值点从点集里排除
        PointSet.Remove(topPoint);
        PointSet.Remove(bottomPoint);
        PointSet.Remove(bottomRightPoint);
        PointSet.Remove(bottomBackPoint);

        //=>极值点获取失败直接返回
        if (topPoint == null)
        {
            return;
        }

        //=>构造第一个面集，是四面体的四个面
        FaceSet.Add(new ConvexHullFace
        {
            Points = new List<ConvexHullPoint> { topPoint, bottomRightPoint, bottomPoint },
        });
        FaceSet.Add(new ConvexHullFace
        {
            Points = new List<ConvexHullPoint> { topPoint, bottomBackPoint, bottomRightPoint },
        });
        FaceSet.Add(new ConvexHullFace
        {
            Points = new List<ConvexHullPoint> { topPoint, bottomPoint, bottomBackPoint },
        });
        FaceSet.Add(new ConvexHullFace
        {
            Points = new List<ConvexHullPoint> { bottomRightPoint, bottomBackPoint, bottomPoint },
        });

        //=>计算冲突图、计算面的极值点及其到极值点的距离
        _CalculatePointFaceConflictSet(PointSet, FaceSet, PointSetOut, FaceOutSet, EdgeFaceDic);

        var executeTimes = 1;
        while (executeTimes++ < maxStep)
        {
            ConvexHullFace maxDisFace = null;
            //=>从面集中，找到一个外部点集不为空且最大外部点距离最大的那个面，然后取该面的最大距离点
            foreach (var face in FaceSet)
            {
                if (FaceOutSet.TryGetValue(face, out var pointsOut) && pointsOut.Count > 0)
                {
                    if (maxDisFace == null || maxDisFace.DistanceFromLimitPoint < face.DistanceFromLimitPoint)
                    {
                        maxDisFace = face;
                    }
                }
            }

            if (maxDisFace == null)
            {
                break;
            }

            //=>取得该二次极值点的外部面集
            var limitPoint = maxDisFace.MaxDistancePoint;
            //=>等待遍历的该点的外部面集
            FacesOut.Clear();
            foreach (var face in PointSetOut[limitPoint])
            {
                FacesOut.Add(face);
            }

            if (FacesOut.Count == 0)
            {
                break;
            }

            //=>取得外部面集每条边，迭代遍历，并和该limitPoint点构成新的三角形
            NewFaceKeyDic.Clear();
            NewFaces.Clear();
            foreach (var face in FacesOut)
            {
                //=>遍历面的每条边
                for (var i = 0; i < face.Points.Count; i++)
                {
                    var edgeStart = face.Points[i];
                    var edgeEnd = face.Points[((i + 1) == face.Points.Count) ? 0 : (i + 1)];

                    //排重、生成新面
                    var tag = _CalculatePointsHashString(edgeStart, edgeEnd, limitPoint);
                    if (!NewFaceKeyDic.TryGetValue(tag, out var existNewFace))
                    {
                        existNewFace = new ConvexHullFace
                        {
                            Points = new List<ConvexHullPoint> { edgeStart, edgeEnd, limitPoint },
                        };

                        FaceSet.Add(existNewFace);
                        //=>辅助结构
                        NewFaceKeyDic.Add(tag, existNewFace);
                        NewFaces.Add(existNewFace);
                    }
                    else
                    {
                        //=>是两个三角形的公共边，公共边不生成面，删掉之前加入的公共边生成的面
                        if (FaceSet.Contains(existNewFace))
                        {
                            FaceSet.Remove(existNewFace);
                        }

                        if (NewFaces.Contains(existNewFace))
                        {
                            NewFaces.Remove(existNewFace);
                        }
                    }
                }
            }

            //=>更新冲突图
            foreach (var newFace in NewFaces)
            {
                //=>新面关联的面的外部点集
                PointsOutMerge.Clear();
                //=>从新面的边去查询所有相邻面，然后查询到所有的外部点集
                for (var i = 0; i < newFace.Points.Count; i++)
                {
                    var edgeStart = newFace.Points[i];
                    var edgeEnd = newFace.Points[((i + 1) == newFace.Points.Count) ? 0 : (i + 1)];
                    var edgeHash = _CalculateEdgeHashString(edgeStart, edgeEnd);
                    if (EdgeFaceDic.TryGetValue(edgeHash, out var linkFaces) && linkFaces.Count > 0)
                    {
                        foreach (var linkFace in linkFaces)
                        {
                            //=>随着凸包构造的进行某些面不一定存在有外部点集
                            if (FaceOutSet.TryGetValue(linkFace, out var outPoints))
                            {
                                foreach (var outPoint in outPoints)
                                {
                                    if (!PointsOutMerge.Contains(outPoint))
                                    {
                                        PointsOutMerge.Add(outPoint);
                                    }
                                }
                            }
                        }
                    }
                }

                foreach (var point in PointsOutMerge)
                {
                    //=>点到三角形法线上的投影长度，也即是点到三角形的距离
                    var projectDis = _CalculateProjectDistance(newFace, point);
                    //=>中心指向目标点的向量与朝外向量处于半平面同侧，则视为点在面的外面
                    var isOutFace = projectDis > 0f;
                    if (isOutFace)
                    {
                        //=>添加到点的外部面集和面的外部点集
                        PointSetOut[point].Add(newFace);

                        //=>生成新面的外部点集容器
                        if (!FaceOutSet.ContainsKey(newFace))
                        {
                            FaceOutSet[newFace] = new HashSet<ConvexHullPoint>();
                        }

                        FaceOutSet[newFace].Add(point);

                        //=>检查投影距离是否更大
                        var dis = Mathf.Abs(projectDis);
                        if (newFace.MaxDistancePoint == null || newFace.DistanceFromLimitPoint < dis)
                        {
                            newFace.DistanceFromLimitPoint = dis;
                            newFace.MaxDistancePoint = point;
                        }
                    }
                }
            }

            //=>将新生成的面，链接到边集中
            foreach (var newFace in NewFaces)
            {
                for (var i = 0; i < newFace.Points.Count; i++)
                {
                    var edgeStart = newFace.Points[i];
                    var edgeEnd = newFace.Points[((i + 1) == newFace.Points.Count) ? 0 : (i + 1)];
                    var edgeHash = _CalculateEdgeHashString(edgeStart, edgeEnd);
                    if (!EdgeFaceDic.TryGetValue(edgeHash, out var linkFaces))
                    {
                        linkFaces = new HashSet<ConvexHullFace>(2);
                        EdgeFaceDic.Add(edgeHash, linkFaces);
                    }

                    linkFaces.Add(newFace);
                }
            }

            //=>当前极值点的外部面集能构成的新三角形已经全部加入，开始剔除无效面
            PointsOutMerge.Clear();
            foreach (var face in FacesOut)
            {
                //=>找到这些面的外部点集，并求并集
                var outPoints = FaceOutSet[face];
                foreach (var point in outPoints.Where(point => !PointsOutMerge.Contains(point)))
                {
                    PointsOutMerge.Add(point);
                }
            }

            //=>从faceSet删除limitPoint的外部面集中的面
            FaceSet.RemoveWhere(f => FacesOut.Contains(f));
            foreach (var outSet in FacesOut)
            {
                //=>从面的外部点集集合移除面
                FaceOutSet.Remove(outSet);
                //=>从边的链接面中删除面
                foreach (var linkFaces in EdgeFaceDic.Values)
                {
                    linkFaces.Remove(outSet);
                }
            }

            //=>从把这些点的外部面集中的失效部分删除掉
            foreach (var point in PointsOutMerge)
            {
                //=>facesOut中的面不再为目标点的外部面集
                PointSetOut[point].RemoveWhere(f => FacesOut.Contains(f));
                if (PointSetOut[point].Count == 0)
                {
                    PointSetOut.Remove(point);
                }
            }

            PointsOutMerge.Clear();
        }
    }

    //=>计算集合中的每个点的外部面集、每个面的外部点集
    private static void _CalculatePointFaceConflictSet(
        HashSet<ConvexHullPoint> points,
        HashSet<ConvexHullFace> faces,
        IDictionary<ConvexHullPoint, HashSet<ConvexHullFace>> pointSetOut,
        IDictionary<ConvexHullFace, HashSet<ConvexHullPoint>> faceOutSet,
        IDictionary<string, HashSet<ConvexHullFace>> edgeFaces)
    {
        foreach (var face in faces)
        {
            for (var i = 0; i < face.Points.Count; i++)
            {
                var edgeStart = face.Points[i];
                var edgeEnd = face.Points[((i + 1) == face.Points.Count) ? 0 : (i + 1)];
                var edgeHash = _CalculateEdgeHashString(edgeStart, edgeEnd);
                if (!edgeFaces.TryGetValue(edgeHash, out var container))
                {
                    container = new HashSet<ConvexHullFace>(2);
                    edgeFaces.Add(edgeHash, container);
                }

                container.Add(face);
            }
        }

        //=>计算每个点的外部面集
        foreach (var point in points)
        {
            foreach (var face in faces)
            {
                //=>点到三角形法线上的投影长度，也即是点到三角形的距离
                var projectDis = _CalculateProjectDistance(face, point);
                //=>中心指向目标点的向量与朝外向量处于半平面同侧，则视为点在面的外面
                var isOutFace = projectDis > 0f;

                //=>某个点是某个面的外部点，则记录一下
                if (isOutFace)
                {
                    //=>初始化点的外部面集容器
                    if (!pointSetOut.TryGetValue(point, out var pointOutFaceSet))
                    {
                        pointOutFaceSet = new HashSet<ConvexHullFace>();
                        pointSetOut.Add(point, pointOutFaceSet);
                    }

                    //=>初始化面的外部点集容器
                    if (!faceOutSet.TryGetValue(face, out var faceOutPointSet))
                    {
                        faceOutPointSet = new HashSet<ConvexHullPoint>();
                        faceOutSet.Add(face, faceOutPointSet);
                    }

                    faceOutPointSet.Add(point);
                    pointOutFaceSet.Add(face);

                    //=>计算面的外部极值点
                    var dis = Mathf.Abs(projectDis);
                    if (face.MaxDistancePoint == null || face.DistanceFromLimitPoint < dis)
                    {
                        face.DistanceFromLimitPoint = dis;
                        face.MaxDistancePoint = point;
                    }
                }
            }
        }
    }

    private static float _CalculateProjectDistance(ConvexHullFace face, ConvexHullPoint point)
    {
        //=>三角形的中心
        var center = (face.Points[0].Position + face.Points[1].Position + face.Points[2].Position) / 3;
        //=>朝外的法线
        var normal = Vector3.Cross(face.Points[1].Position - face.Points[0].Position,
            face.Points[2].Position - face.Points[1].Position).normalized;
        //=>点到三角形法线上的投影长度，也即是点到三角形的距离
        var projectDis = Vector3.Dot(normal, point.Position - center);
        if (Mathf.Abs(projectDis) < 0.0001f)
        {
            projectDis = 0;
        }

        return projectDis;
    }

    private static string _CalculatePointsHashString(ConvexHullPoint edgeStart, ConvexHullPoint edgeEnd,
        ConvexHullPoint thirdPoint)
    {
        var minIndex = Mathf.Min(Mathf.Min(thirdPoint.Index, edgeStart.Index), edgeEnd.Index);
        var maxIndex = Mathf.Max(Mathf.Max(thirdPoint.Index, edgeStart.Index), edgeEnd.Index);
        var middleIndex = (thirdPoint.Index != minIndex && thirdPoint.Index != maxIndex)
            ? thirdPoint.Index
            : ((edgeStart.Index != minIndex && edgeStart.Index != maxIndex) ? edgeStart.Index : edgeEnd.Index);
        return $"{minIndex}_{middleIndex}_{maxIndex}";
    }

    private static string _CalculateEdgeHashString(ConvexHullPoint edgeStart, ConvexHullPoint edgeEnd)
    {
        var minIndex = Mathf.Min(edgeEnd.Index, edgeStart.Index);
        var maxIndex = Mathf.Max(edgeEnd.Index, edgeStart.Index);
        return $"{minIndex}_{maxIndex}";
    }
}