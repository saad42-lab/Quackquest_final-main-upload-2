using UnityEngine;
using System;
using System.Collections.Generic;
using Supabase;
using static Supabase.Postgrest.Constants;
using Cysharp.Threading.Tasks;

namespace DashingDuck.Business
{
    public static class BusinessHandler
    {
        /// <summary>
        /// Fetches all the businesses from Supabase in a list.
        /// </summary>
        /// <param name="columnFilter">Column name to filter by (e.g. "Category", "ShopName")</param>
        /// <param name="filterParam">Value to match in that column (optional)</param>
        /// <returns>A list of BusinessModel records from Supabase.</returns>
        public static async Task<List<BusinessModel>> FetchAllBusinesses(string columnFilter = null, string filterParam = null)
        {
            try
            {
                var client = SupabaseManager.Instance.SupabaseClient;
                var query = client.From<BusinessModel>();

                // Only add filter if both values are provided
                if (!string.IsNullOrEmpty(columnFilter) && !string.IsNullOrEmpty(filterParam))
                    query = (Supabase.Interfaces.ISupabaseTable<BusinessModel, Supabase.Realtime.RealtimeChannel>)query.Filter(columnFilter, Supabase.Postgrest.Constants.Operator.Equals, filterParam);

                // Execute query
                var response = await query.Get();

                return response.Models;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error fetching businesses: {ex.Message}");
                return new List<BusinessModel>();
            }
        }
    }
}
