#region License
// 
// Copyright (c) 2013, Kooboo team
// 
// Licensed under the BSD License
// See the file LICENSE.txt for details.
// 
#endregion
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Kooboo.CMS.Caching;
namespace Kooboo.CMS.Web.Areas.Sites.Controllers
{
    /// <summary>
    /// 跨 AppDomain 的缓存失效通道。调用方是其他站点进程，不携带登录 Cookie，
    /// 因此不能加登录授权，否则会中断多站点缓存失效链路。
    /// 注意：source 参数可被伪造，仅用于排除自身应用域的重复调用，不构成安全边界。
    /// 后续应改为共享密钥（appSettings 配置）校验；当前在全局授权过滤器中显式排除。
    /// </summary>
    public class CacheController : Controller
    {
        public virtual ActionResult Clear(string objectCacheName, string cacheKey, string source)
        {
            if (source != AppDomain.CurrentDomain.FriendlyName)
            {
                if (!string.IsNullOrEmpty(cacheKey))
                {
                    var objectCache = CacheManagerFactory.DefaultCacheManager.GetObjectCache(objectCacheName);
                    if (objectCache != null)
                    {
                        objectCache.SetExpired(cacheKey);
                        //objectCache[cacheKey] = null;
                    }
                }
                else
                {
                    CacheManagerFactory.DefaultCacheManager.Clear(objectCacheName);
                }
            }
            return null;
        }

    }
}
