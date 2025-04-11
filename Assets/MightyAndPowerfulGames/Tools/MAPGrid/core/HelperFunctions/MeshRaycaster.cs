using System.Collections.Generic;
using UnityEngine;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using System;

namespace MightyAndPowerfulGames
{
    public static class MeshRaycaster
    {
        public struct MeshRaycastHit
        {
            public Vector3 point;
            public float distance;
            public Vector3 normal;

            public MeshRaycastHit(Vector3 newPoint, float newDistance, Vector3 newNormal)
            {
                point = newPoint;
                distance = newDistance;
                normal = newNormal;
            }
        }

        [BurstCompile]
        public struct RaycastMeshJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Vector3> vertices;
            [ReadOnly] public NativeArray<int> triangles;
            [ReadOnly] public Matrix4x4 localToWorldMatrix;
            [ReadOnly] public Ray ray;
            public NativeArray<float> hitDistances;
            public NativeArray<Vector3> hitNormals;

            public void Execute(int index)
            {
                int a = triangles[index * 3];
                int b = triangles[index * 3 + 1];
                int c = triangles[index * 3 + 2];

                // Transform vertices from local to world space
                Vector3 v0 = localToWorldMatrix.MultiplyPoint3x4(vertices[a]);
                Vector3 v1 = localToWorldMatrix.MultiplyPoint3x4(vertices[b]);
                Vector3 v2 = localToWorldMatrix.MultiplyPoint3x4(vertices[c]);

                float distance = IntersectRayTriangle(ray, v0, v1, v2);
                if (!float.IsNaN(distance))
                {
                    // Store the hit information
                    hitDistances[index] = distance;
                    hitNormals[index] = Vector3.Cross(v2 - v1, v0 - v1).normalized;
                }
                else
                {
                    // No hit
                    hitDistances[index] = float.PositiveInfinity;
                }
            }

            private static float IntersectRayTriangle(Ray ray, Vector3 v0, Vector3 v1, Vector3 v2)
            {
                const float kEpsilon = 0.000001f;

                // edges
                Vector3 e1 = v1 - v0;
                Vector3 e2 = v2 - v0;

                Vector3 h = Vector3.Cross(ray.direction, e2);
                float a = Vector3.Dot(e1, h);
                if (a > -kEpsilon && a < kEpsilon)
                    return float.NaN;

                float f = 1.0f / a;
                Vector3 s = ray.origin - v0;
                float u = f * Vector3.Dot(s, h);
                if (u < 0.0f || u > 1.0f)
                    return float.NaN;

                Vector3 q = Vector3.Cross(s, e1);
                float v = f * Vector3.Dot(ray.direction, q);
                if (v < 0.0f || u + v > 1.0f)
                    return float.NaN;

                float t = f * Vector3.Dot(e2, q);
                return t > kEpsilon ? t : float.NaN;
            }
        }

        public static bool RayCastMesh(Vector3 position, Vector3 direction, MeshFilter meshFilter, out MeshRaycastHit hitResult, float maxDistance = 1000f)
        {
            hitResult = default;
            if (meshFilter == null)
                return false;

            Mesh mesh = meshFilter.sharedMesh;
            Vector3[] meshVertices = mesh.vertices;
            int[] meshTriangles = mesh.triangles;

            // Convert mesh data to NativeArrays
            NativeArray<Vector3> vertices = new NativeArray<Vector3>(meshVertices, Allocator.TempJob);
            NativeArray<int> triangles = new NativeArray<int>(meshTriangles, Allocator.TempJob);

            NativeArray<float> hitDistances = new NativeArray<float>(meshTriangles.Length / 3, Allocator.TempJob);
            NativeArray<Vector3> hitNormals = new NativeArray<Vector3>(meshTriangles.Length / 3, Allocator.TempJob);

            Ray ray = new Ray(position, direction.normalized);

            // Get the local-to-world transformation matrix
            Matrix4x4 localToWorldMatrix = meshFilter.transform.localToWorldMatrix;

            // Create the job
            RaycastMeshJob raycastJob = new RaycastMeshJob
            {
                vertices = vertices,
                triangles = triangles,
                ray = ray,
                localToWorldMatrix = localToWorldMatrix,
                hitDistances = hitDistances,
                hitNormals = hitNormals
            };

            // Schedule and complete the job
            JobHandle jobHandle = raycastJob.Schedule(meshTriangles.Length / 3, 64);
            jobHandle.Complete();

            bool hitDetected = false;
            float closestDistance = float.PositiveInfinity;
            Vector3 closestNormal = Vector3.zero;

            // Process the results
            for (int i = 0; i < hitDistances.Length; i++)
            {
                if (hitDistances[i] < closestDistance && hitDistances[i] < maxDistance)
                {
                    closestDistance = hitDistances[i];
                    closestNormal = hitNormals[i];
                    hitDetected = true;
                }
            }

            // If a hit was detected, set the hitResult
            if (hitDetected)
            {
                hitResult = new MeshRaycastHit(position + direction * closestDistance, closestDistance, closestNormal);
            }

            // Ensure NativeArrays are disposed
            if (vertices.IsCreated) vertices.Dispose();
            if (triangles.IsCreated) triangles.Dispose();
            if (hitDistances.IsCreated) hitDistances.Dispose();
            if (hitNormals.IsCreated) hitNormals.Dispose();

            return hitDetected;
        }
    }
}