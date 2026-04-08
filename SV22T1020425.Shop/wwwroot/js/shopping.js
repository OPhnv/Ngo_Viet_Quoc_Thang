// Thêm sản phẩm vào giỏ
function addCartItem(productId) {
    console.log("ADD:", productId);

    $.post("/Order/AddCartItem",
        { productId: productId, quantity: 1 },
        function (res) {
            if (res.code == 1) {
                alert("Đã thêm vào giỏ hàng");

                if (typeof loadCartCount === "function") loadCartCount();

                if ($("#cartContainer").length) {
                    $("#cartContainer").load("/Order/ShowCart");
                }
            } else {
                if (res.message === "Vui lòng đăng nhập") {
                    showLoginAlert("Vui lòng đăng nhập để thêm sản phẩm vào giỏ hàng");
                } else {
                    alert(res.message);
                }
            }
        }).fail(function (xhr) {
            if (xhr.status === 401) {
                showLoginAlert("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại");
            } else {
                alert("Có lỗi xảy ra. Vui lòng thử lại sau");
            }
        });
}

// Mua ngay (Chuyển hướng thẳng)
function buyNow(productId) {
    window.location.href = "/Order/BuyNow?productId=" + productId;
}

// Thông báo & Điều hướng đăng nhập
function showLoginAlert(message, redirectAfterLogin = false) {
    if (redirectAfterLogin) {
        localStorage.setItem("redirectAfterLogin", window.location.href);
    }

    if (confirm(message + "\n\nBạn có muốn đăng nhập ngay không?")) {
        window.location.href = "/Account/Login?returnUrl=" + encodeURIComponent(window.location.href);
    }
}

// API Cập nhật số lượng
function updateCart(productId, qty) {
    $.post("/Order/UpdateCartItem",
        { productId: productId, quantity: qty },
        function (res) {
            if (res.code == 1) {
                let price = parseFloat($("#total-" + productId).attr("data-price")) || 0;
                let total = price * qty;
                $("#total-" + productId).text(total.toLocaleString("vi-VN") + " đ");

                if (typeof loadCartCount === "function") loadCartCount();
                window.location.reload();
            }
        }).fail(function (xhr) {
            if (xhr.status === 401) {
                showLoginAlert("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập để cập nhật giỏ hàng");
            }
        });
}

// Tính toán tổng tiền trên giao diện
function updateCartTotal() {
    let sum = 0;

    // Duyệt từng dòng sản phẩm
    $("tr[id^='row-']").each(function () {
        let productId = this.id.replace("row-", "");
        let price = parseFloat($("#total-" + productId).attr("data-price")) || 0;
        let qty = parseInt($("#qty-" + productId).val()) || 0;

        sum += price * qty;
    });

    // Cập nhật hiển thị
    let totalElement = $("#cart-total");
    if (totalElement.length) {
        totalElement.text(sum.toLocaleString("vi-VN") + " đ");
    }

    return sum;
}

// Xóa sạch giỏ hàng
function clearCart() {
    $.post("/Order/ClearCart", function (res) {
        if (res.code == 1) {
            $("#cartContainer").html('<div class="text-center"><p>Giỏ hàng trống</p></div>');
            $("#cart-summary").hide();
            updateCartTotal();
            loadCartCount();
        } else {
            alert(res.message);
        }
    }).fail(function (xhr) {
        if (xhr.status === 401) showLoginAlert("Phiên đăng nhập hết hạn");
    });
}

// Xóa một sản phẩm
function deleteCartItem(productId) {
    $.post("/Order/DeleteCartItem", { productId: productId }, function (res) {
        if (res.code == 1) {
            $("#row-" + productId).fadeOut(200, function () {
                $(this).remove();
                if ($("tr[id^='row-']").length == 0) {
                    $("#cartContainer").html('<div class="text-center"><p>Giỏ hàng trống</p></div>');
                    $("#cart-summary").remove();
                } else {
                    updateCartTotal();
                }
            });
            loadCartCount();
        }
    }).fail(function (xhr) {
        if (xhr.status === 401) showLoginAlert("Phiên đăng nhập hết hạn");
    });
}

// Hiển thị modal xác nhận xóa
function showDeleteModal(productId) {
    $("#deleteModalContent").load("/Order/DeleteCartItem?productId=" + productId, function () {
        let modal = new bootstrap.Modal(document.getElementById('deleteModal'));
        modal.show();
    });
}

// Tăng/Giảm số lượng nhanh
function changeQty(productId, delta) {
    let qtyInput = document.getElementById(`qty-${productId}`);
    let newQty = parseInt(qtyInput.value) + delta;
    if (newQty < 1) newQty = 1;

    qtyInput.value = newQty;

    let price = parseFloat($("#total-" + productId).attr("data-price"));
    $("#total-" + productId).text(total.toLocaleString("vi-VN") + " đ");

    updateCartTotal();
    updateCart(productId, newQty);
    }