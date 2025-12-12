// ========== STICKY HEADER + ĐỔI MÀU KHI CUỘN ==========
const header = document.getElementById('siteHeader');
if (header) {
    window.addEventListener('scroll', () => {
        if (window.scrollY > 130) {
            header.classList.add('scrolled');
        } else {
            header.classList.remove('scrolled');
        }
    });
}
// ========== MOBILE NAV TOGGLE ==========
const navToggle = document.querySelector('.nav-toggle');
const navMenu = document.querySelector('.nav-menu');

if (navToggle && navMenu) {
    navToggle.addEventListener('click', () => {
        navMenu.classList.toggle('open');
    });
}

// ========== SCROLL ANIMATIONS (fade-in / slide-in) ==========
const animatedEls = document.querySelectorAll('.animate-on-scroll');

const observer = new IntersectionObserver(
    (entries) => {
        entries.forEach((entry) => {
            if (entry.isIntersecting) {
                entry.target.classList.add('in-view');
                // chỉ animate 1 lần
                observer.unobserve(entry.target);
            }
        });
    },
    {
        threshold: 0.15
    }
);

animatedEls.forEach((el) => observer.observe(el));

// ========== HERO PARALLAX BACKGROUND ==========
const heroBg = document.querySelector('.hero-bg');
window.addEventListener('scroll', () => {
    const offset = window.scrollY * 0.25; // parallax nhẹ
    if (heroBg) {
        heroBg.style.transform = `translateY(${offset}px) scale(1.05)`;
    }
});

// ========== PRODUCT SLIDER (AUTO-PLAY) ==========
const slider = document.getElementById('productSlider');
const prevBtn = document.querySelector('.slider-arrow.prev');
const nextBtn = document.querySelector('.slider-arrow.next');

let sliderIndex = 0;
let sliderInterval;

function updateSlider(direction = 1) {
    const cards = slider.querySelectorAll('.product-card');
    const total = cards.length;
    if (total === 0) return;

    sliderIndex = (sliderIndex + direction + total) % total;

    const cardWidth = cards[0].offsetWidth + 24; // width + gap approx
    slider.scrollTo({
        left: sliderIndex * cardWidth,
        behavior: 'smooth'
    });
}

function startSliderAutoPlay() {
    stopSliderAutoPlay();
    sliderInterval = setInterval(() => updateSlider(1), 4000);
}

function stopSliderAutoPlay() {
    if (sliderInterval) clearInterval(sliderInterval);
}

if (slider) {
    startSliderAutoPlay();

    slider.addEventListener('mouseenter', stopSliderAutoPlay);
    slider.addEventListener('mouseleave', startSliderAutoPlay);
}

if (prevBtn) {
    prevBtn.addEventListener('click', () => updateSlider(-1));
}
if (nextBtn) {
    nextBtn.addEventListener('click', () => updateSlider(1));
}

// ========== BUTTON RIPPLE EFFECT ==========
document.addEventListener('click', function (e) {
    const target = e.target.closest('.ripple');
    if (!target) return;

    const circle = document.createElement('span');
    const diameter = Math.max(target.clientWidth, target.clientHeight);
    const radius = diameter / 2;

    circle.style.width = circle.style.height = `${diameter}px`;
    circle.style.left = `${e.clientX - target.getBoundingClientRect().left - radius}px`;
    circle.style.top = `${e.clientY - target.getBoundingClientRect().top - radius}px`;
    circle.classList.add('ripple-circle');

    const existing = target.getElementsByClassName('ripple-circle')[0];
    if (existing) {
        existing.remove();
    }

    target.appendChild(circle);

    setTimeout(() => circle.remove(), 600);
});

// ========== MICRO-INTERACTIONS: ICON BOUNCE ==========
document.querySelectorAll('[data-bounce]').forEach((btn) => {
    btn.addEventListener('click', () => {
        btn.classList.remove('bouncing');
        void btn.offsetWidth; // force reflow
        btn.classList.add('bouncing');
    });
});

// ========== SLIDER THƯƠNG HIỆU (BRANDS) ==========
const brandsSlider = document.getElementById('brandsSlider');
const brandsPrev = document.querySelector('.brands-arrow.prev');
const brandsNext = document.querySelector('.brands-arrow.next');

if (brandsSlider) {
    const getScrollStep = () => brandsSlider.clientWidth * 0.7; // 70% chiều rộng mỗi lần

    // --- AUTO SCROLL QUA LẠI ---
    let autoScrollId = null;
    let autoDirection = 1; // 1 = sang phải, -1 = sang trái
    const AUTO_STEP = 1;   // px mỗi lần
    const AUTO_INTERVAL = 30; // ms mỗi bước ~ 33px/giây

    function autoScrollTick() {
        const maxScrollLeft = brandsSlider.scrollWidth - brandsSlider.clientWidth;
        if (maxScrollLeft <= 0) return;

        // Đổi hướng ở 2 đầu
        if (brandsSlider.scrollLeft <= 0) {
            autoDirection = 1;
        } else if (brandsSlider.scrollLeft >= maxScrollLeft) {
            autoDirection = -1;
        }

        brandsSlider.scrollLeft += AUTO_STEP * autoDirection;
    }

    function startAutoScroll() {
        if (!autoScrollId) {
            autoScrollId = setInterval(autoScrollTick, AUTO_INTERVAL);
        }
    }

    function stopAutoScroll() {
        if (autoScrollId) {
            clearInterval(autoScrollId);
            autoScrollId = null;
        }
    }

    // Bắt đầu auto scroll khi load
    startAutoScroll();

    // --- NÚT TRÁI / PHẢI ---
    if (brandsPrev) {
        brandsPrev.addEventListener('click', () => {
            stopAutoScroll();
            brandsSlider.scrollBy({ left: -getScrollStep(), behavior: 'smooth' });
            autoDirection = -1; // sau đó auto chạy ngược lại
            setTimeout(startAutoScroll, 800);
        });
    }

    if (brandsNext) {
        brandsNext.addEventListener('click', () => {
            stopAutoScroll();
            brandsSlider.scrollBy({ left: getScrollStep(), behavior: 'smooth' });
            autoDirection = 1; // sau đó auto chạy xuôi
            setTimeout(startAutoScroll, 800);
        });
    }

    // --- DRAG BẰNG CHUỘT ---
    let isDown = false;
    let startX;
    let scrollLeft;
    let hasMoved = false;

    brandsSlider.addEventListener('mousedown', (e) => {
        if (e.button !== 0) return; // chỉ chuột trái
        isDown = true;
        hasMoved = false;
        brandsSlider.classList.add('is-dragging');
        startX = e.pageX - brandsSlider.offsetLeft;
        scrollLeft = brandsSlider.scrollLeft;
        stopAutoScroll();
        e.preventDefault();
    });

    window.addEventListener('mouseup', () => {
        if (!isDown) return;
        isDown = false;
        brandsSlider.classList.remove('is-dragging');
        setTimeout(startAutoScroll, 600);
    });

    brandsSlider.addEventListener('mouseleave', () => {
        isDown = false;
        brandsSlider.classList.remove('is-dragging');
    });

    brandsSlider.addEventListener('mousemove', (e) => {
        if (!isDown) return;
        e.preventDefault();
        hasMoved = true;
        const x = e.pageX - brandsSlider.offsetLeft;
        const walk = (x - startX) * 1.2;
        brandsSlider.scrollLeft = scrollLeft - walk;
    });

    // Nếu vừa drag xong thì không để click logo kích hoạt
    brandsSlider.addEventListener('click', (e) => {
        if (hasMoved) {
            e.preventDefault();
            e.stopPropagation();
        }
    }, true);

    // Dừng auto khi hover, chạy lại khi rời chuột (nếu không đang kéo)
    brandsSlider.addEventListener('mouseenter', () => {
        stopAutoScroll();
    });

    brandsSlider.addEventListener('mouseleave', () => {
        if (!isDown) startAutoScroll();
    });
}
// ========== HEADER SEARCH TOGGLE ==========
const searchOverlay = document.getElementById('headerSearch');
const btnToggleSearch = document.getElementById('btnToggleSearch');
const btnCloseSearch = document.getElementById('btnCloseSearch');

if (btnToggleSearch && searchOverlay) {
    btnToggleSearch.addEventListener('click', () => {
        searchOverlay.classList.toggle('open');
        const input = searchOverlay.querySelector('input[name="searchTerm"]');
        if (searchOverlay.classList.contains('open') && input) {
            input.focus();
        }
    });
}

if (btnCloseSearch && searchOverlay) {
    btnCloseSearch.addEventListener('click', () => {
        searchOverlay.classList.remove('open');
    });
}
// ===== FLOATING CONTACT WIDGET =====
document.addEventListener('DOMContentLoaded', function () {
    const fab = document.getElementById('contactFab');
    const toggle = document.getElementById('contactFabToggle');
    if (!fab || !toggle) return;

    toggle.addEventListener('click', function (e) {
        e.stopPropagation();
        fab.classList.toggle('open');
    });

    // Click ra ngoài thì đóng menu
    document.addEventListener('click', function (e) {
        if (!fab.contains(e.target)) {
            fab.classList.remove('open');
        }
    });
});