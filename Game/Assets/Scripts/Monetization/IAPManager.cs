using System;
using ExpertParkmaster.Training;
using UnityEngine;

#if UNITY_PURCHASING
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
#endif

namespace ExpertParkmaster.Monetization
{
    /// <summary>
    /// Unity IAP skeleton. Wire products in the IAP catalog, then build for device.
    /// In Editor, use SimulatePurchaseForTesting().
    /// </summary>
    public class IAPManager : MonoBehaviour
#if UNITY_PURCHASING
        , IDetailedStoreListener
#endif
    {
        [SerializeField] private LessonUnlockService lessonUnlocks;

        public event Action<string> PurchaseSucceeded;
        public event Action<string, string> PurchaseFailedEvent;

#if UNITY_PURCHASING
        private IStoreController storeController;
        private IExtensionProvider extensionProvider;
#endif

        public void Configure(LessonUnlockService unlockService)
        {
            lessonUnlocks = unlockService;
        }

        private void Start()
        {
            InitializePurchasing();
        }

        public void InitializePurchasing()
        {
#if UNITY_PURCHASING
            if (storeController != null)
            {
                return;
            }

            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            builder.AddProduct(MonetizationCatalog.LessonAccel, ProductType.NonConsumable);
            builder.AddProduct(MonetizationCatalog.LessonCoast, ProductType.NonConsumable);
            builder.AddProduct(MonetizationCatalog.LessonStop, ProductType.NonConsumable);
            builder.AddProduct(MonetizationCatalog.LessonInch, ProductType.NonConsumable);
            UnityPurchasing.Initialize(this, builder);
#else
            Debug.Log("[IAP] Unity Purchasing package not active yet. Editor/test purchases use SimulatePurchaseForTesting().");
#endif
        }

        public void PurchaseLesson(LessonType lesson)
        {
            string productId = MonetizationCatalog.GetProductId(lesson);
            if (string.IsNullOrEmpty(productId))
            {
                PurchaseFailedEvent?.Invoke(productId, "Lesson is free or unknown.");
                return;
            }

#if UNITY_PURCHASING
            if (storeController == null)
            {
                PurchaseFailedEvent?.Invoke(productId, "Store not initialized.");
                return;
            }

            storeController.InitiatePurchase(productId);
#else
            SimulatePurchaseForTesting(productId);
#endif
        }

        public void SimulatePurchaseForTesting(string productId)
        {
            lessonUnlocks?.UnlockLessonByProduct(productId, "simulated");
            PurchaseSucceeded?.Invoke(productId);
            Debug.Log($"[IAP] Simulated purchase: {productId}");
        }

#if UNITY_PURCHASING
        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            storeController = controller;
            extensionProvider = extensions;
            Debug.Log("[IAP] Store initialized.");
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            Debug.LogWarning($"[IAP] Init failed: {error}");
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            Debug.LogWarning($"[IAP] Init failed: {error} — {message}");
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            string productId = args.purchasedProduct.definition.id;
            lessonUnlocks?.UnlockLessonByProduct(productId, "iap");
            PurchaseSucceeded?.Invoke(productId);
            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
        {
            PurchaseFailedEvent?.Invoke(product.definition.id, reason.ToString());
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription description)
        {
            PurchaseFailedEvent?.Invoke(product.definition.id, description.message);
        }
#endif
    }
}