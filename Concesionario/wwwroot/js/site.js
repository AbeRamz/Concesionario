document.addEventListener("DOMContentLoaded", function () {

    /* Carrusel */
    if (typeof iniciarObserver === "function") {
        iniciarObserver();
    }

    const container = document.querySelector(".carousel-container");
    if (!container) {
        console.log("No hay carrusel en esta pagina");

    } else {
        const track = container.querySelector(".carousel");
        let slides = container.querySelectorAll(".slide");

        const btnNext = container.querySelector(".next");
        const btnPrev = container.querySelector(".prev");

        const indicatorsContainer = container.querySelector(".carousel-indicators");

        if (!indicatorsContainer) {
            console.warn("No hay contenedor de indicadores");
        }

        let index = 1;

        console.log(btnNext, btnPrev);

        if (slides.length <= 1) {

            console.log("Modo simple activado");
            index = 0;

            function updateSimple() {
                track.style.transition = "transform 0.6s ease";
                track.style.transform = `translateX(-${index * container.clientWidth}px)`;
            }

            btnNext.addEventListener("click", () => {
                index = (index + 1) % slides.length;
                updateSimple();
            });

            btnPrev.addEventListener("click", () => {
                index = (index - 1 + slides.length) % slides.length;
                updateSimple();
            });

            window.addEventListener("resize", () => {
                track.style.transition = "none";
                track.style.transform = `translateX(-${index * container.clientWidth}px)`;
            });

            return;
        }

        let intervalTime = 4000;

        /* Loop Infinito (clonado) */
        const firstClone = slides[0].cloneNode(true);
        const lastClone = slides[slides.length - 1].cloneNode(true);

        track.appendChild(firstClone);
        track.insertBefore(lastClone, slides[0]);

        slides = container.querySelectorAll(".slide");

        updatePosition(false);

        /* Indicadores Dinamicos */
        if (indicatorsContainer) {
            for (let i = 0; i < slides.length - 2; i++) {
                const dot = document.createElement("span");
                dot.classList.add("indicator");
                if (i === 0) dot.classList.add("active");
                dot.dataset.index = i + 1;
                indicatorsContainer.appendChild(dot);
            }
        }

        const indicators = indicatorsContainer
            ? container.querySelectorAll(".indicator")
            : [];

        function updateIndicators() {
            indicators.forEach(dot => dot.classList.remove("active"));

            let realIndex = index - 1;

            if (realIndex < 0)
                realIndex = indicators.length - 1;

            if (realIndex >= indicators.length)
                realIndex = 0;

            indicators[realIndex].classList.add("active");
        }

        /* Movimiento */
        function updatePosition(withTransition = true) {

            console.log("Slide width:", container.clientWidth);
            const slideWidth = slides[0].clientWidth;

            if (withTransition) {
                track.style.transition = "transform 0.6s ease";
            } else {
                track.style.transition = "none";
            }

            track.style.transform = `translateX(-${index * slideWidth}px)`;
        }

        track.addEventListener("transitionend", () => {

            if (index === slides.length - 1) {
                index = 1;
                updatePosition(false);
            }

            if (index === 0) {
                index = slides.length - 2;
                updatePosition(false);
            }

        });

        function moveSlide() {
            if (index >= slides.length) {
                index = slides.length - 1;
            }

            if (index < 0) {
                index = 0;
            }

            updatePosition(true);
            updateIndicators();
        }

        btnNext.addEventListener("click", () => {
            index++;
            moveSlide();
            startAutoplay();
        });

        btnPrev.addEventListener("click", () => {
            index--;
            moveSlide();
            startAutoplay();
        });

        window.addEventListener("resize", () => {
            updatePosition(false);
        });

        slides = container.querySelectorAll(".slide");
        if (slides.length <= 4) {
            intervalTime = 8000;
        }

        updatePosition(false);

        /* Autoplay */
        let autoplay;
        let isHovering = false;
        function startAutoplay() {
            if (isHovering) return;

            stopAutoplay();

            autoplay = setInterval(() => {
                index++;
                moveSlide();

            }, intervalTime);
        }

        function stopAutoplay() {
            clearInterval(autoplay);
        }

        container.addEventListener("mouseenter", () => {
            isHovering = true;
            stopAutoplay();
        });

        container.addEventListener("mouseleave", () => {
            isHovering = false;
            startAutoplay();
        })

        container.addEventListener("touchstart", stopAutoplay);
        container.addEventListener("touchend", startAutoplay);

        startAutoplay();

        /* Click en Indicadores */
        indicators.forEach(dot => {
            dot.addEventListener("click", () => {
                index = parseInt(dot.dataset.index);
                moveSlide();
            });
        });

        /* Soporte Táctil */
        let startX = 0;

        container.addEventListener("touchstart", e => {
            startX = e.touches[0].clientX;
        });

        container.addEventListener("touchend", e => {
            let endX = e.changedTouches[0].clientX;

            const swipeThreshold = 60;

            if (startX - endX > swipeThreshold) btnNext.click();
            if (endX - startX > swipeThreshold) btnPrev.click();
        });

        document.addEventListener("visibilitychange", () => {
            if (document.hidden) {
                stopAutoplay();
            } else {
                startAutoplay();
            }
        });
    }

    /* Throttle */
    function throttle(func, limit) {
        let inThrottle;

        return function () {
            const args = arguments;
            const context = this;

            if (!inThrottle) {
                func.apply(this, arguments);
                inThrottle = true;

                setTimeout(() => inThrottle = false, limit);
            }
        }
    }

    //Marcas
    document.addEventListener("DOMContentLoaded", () => {

        const cards = document.querySelectorAll(".marca-card");

        if (cards.length === 0) return;

        const observer = new IntersectionObserver(entries => {

            entries.forEach(entry => {

                if (entry.isIntersecting) {
                    requestAnimationFrame(() => {
                        entry.target.classList.add("visible");
                    });

                    observer.unobserve(entry.target);
                }

            });

        }, { threshold: 0.15 });

        cards.forEach(card => observer.observe(card));

        setTimeout(() => {
            cards.forEach(card => card.classList.add("visible"));
        }, 300);
    });

    function getToken() {
        return localStorage.getItem("jwt");
    }

    async function fetchConAuth(url, options = {}) {
        let token = getToken();

        options.headers = {
            "Authorization": "Bearer" + token
        };

        let response = await fetch(url, options);

        if (response.status === 401) {
            const refreshToken = localStorage.getItem("refreshToken");
            const refreshResponse = await fetch("/api/auth/refresh", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({ refreshToken })
            });

            if (!refreshResponse.ok) {
                logout();
                return;
            }

            const data = await refreshResponse.json();

            localStorage.setItem("jwt", data.token);
            localStorage.setItem("refreshToken", data.token);
            
            options.headers["Authorization"] = "Bearer" + data.token;
            response = await fetch(url, options);
        }

        return response;
    }

    function guardarTipo(tipo) {
        localStorage.setItem("tipo", tipo);
    }
});