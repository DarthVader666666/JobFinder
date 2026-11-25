import axios from "axios";
import store from "./vuex/store";

const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL,
  withCredentials: true,
});

let isRefreshing = false;
let failedQueue = [];

const processQueue = (error) => {
  failedQueue.forEach((prom) => {
    if (error) {
      prom.reject(error);
    } else {
      prom.resolve();
    }
  });
  failedQueue = [];
};

api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error.config;

    if (originalRequest.url === "/auth/refreshToken") {
      return Promise.reject(error);
    }

    if (error.response?.status === 401 && !originalRequest._retry) {
      if (isRefreshing) {
        return new Promise((resolve, reject) => {
          failedQueue.push({ resolve, reject });
        })
          .then(() => api(originalRequest))
          .catch((err) => Promise.reject(err));
      }

      originalRequest._retry = true;
      isRefreshing = true;

      try {
        await api.post("/auth/refreshToken");
        processQueue(null);
        return api(originalRequest);
      } catch (refreshError) {
        processQueue(refreshError);

        store.commit("setIsAuthenticated", false);
        return Promise.reject(refreshError);
      } finally {
        isRefreshing = false;
      }
    }

    return Promise.reject(error);
  },
);

export const helper = {
  api: api,
  convertSalaries(selectedCurrency) {
    var apiCurrency = this.getNbrbApiCurrency(selectedCurrency);

    store.state.filteredJobs.forEach((jobs) => {
      jobs.forEach((job) => {
        if (
          job.salary &&
          job.salary.currency &&
          job.salary.currency != selectedCurrency
        ) {
          const jobCurrency = this.getNbrbApiCurrency(job.salary.currency);
          this.convert(job, jobCurrency, selectedCurrency, apiCurrency);
        }
      });
    });
  },
  convert(job, jobCurrency, selectedCurrency, apiCurrency) {
    if (job.originalSalary?.currency === selectedCurrency) {
      job.salary.min = job.originalSalary.min;
      job.salary.max = job.originalSalary.max;
      job.salary.currency = job.originalSalary.currency;

      return;
    }

    const bynData = { Cur_OfficialRate: 1, Cur_Scale: 1 };

    const jobCurrencyData =
      jobCurrency === "BYN"
        ? bynData
        : store.getters.getCurrencyData.rates.find(
            (x) => x.Cur_Abbreviation === jobCurrency,
          );

    const apiCurrencyData =
      apiCurrency === "BYN"
        ? bynData
        : store.getters.getCurrencyData.rates.find(
            (x) => x.Cur_Abbreviation === apiCurrency,
          );

    const jobRate =
      jobCurrencyData.Cur_OfficialRate / jobCurrencyData.Cur_Scale;
    const convertRate =
      apiCurrencyData.Cur_OfficialRate / apiCurrencyData.Cur_Scale;

    const rate = jobRate / convertRate;

    job.salary.min = Math.round(job.salary.min * rate);
    job.salary.max = Math.round(job.salary.max * rate);
    job.salary.currency = selectedCurrency;
  },
  getNbrbApiCurrency(currency) {
    var apiCurrency = "BYN";

    switch (currency) {
      case "$":
        apiCurrency = "USD";
        break;
      case "€":
        apiCurrency = "EUR";
        break;
      case "₽":
        apiCurrency = "RUB";
        break;
      case "₸":
        apiCurrency = "KZT";
        break;
      case "₾":
        apiCurrency = "GEL";
        break;
      case "₼":
        apiCurrency = "AZN";
        break;
      case "so'm":
        apiCurrency = "UZS";
        break;
    }

    return apiCurrency;
  },
  async updateCurrencyRates() {
    const now = new Date();
    const currentDate = new Date(
      now.getFullYear(),
      now.getMonth(),
      now.getDate(),
    );

    const currencyData = store.getters.getCurrencyData;

    if (
      currencyData.rates === null ||
      currencyData.date === null ||
      currencyData.date < currentDate
    ) {
      await store.dispatch("downloadCurrencyRates");
    }
  },
  areJobsEqual(job1, job2) {
    return (
      job1.title === job2.title &&
      job1.source === job2.source &&
      job1.location === job2.location &&
      job1.company === job2.company &&
      job1.experience === job2.experience &&
      job1.timePosted === job2.timePosted
    );
  },
  checkUncheckSavedJob(savedJob) {
    store.state.filteredJobs.forEach((jobGroup) => {
      var filteredJob = jobGroup.find((fj) =>
        helper.areJobsEqual(fj, savedJob),
      );
      if (filteredJob) {
        filteredJob.saved = savedJob.saved;
        return;
      }
    });

    store.state.bufferedJobs.forEach((jobGroup) => {
      var bufferedJob = jobGroup.find((bj) =>
        helper.areJobsEqual(bj, savedJob),
      );
      if (bufferedJob) {
        bufferedJob.saved = savedJob.saved;
        return;
      }
    });
  },
  checkSavedJobs() {
    store.state.savedJobs.forEach((sj) => {
      this.checkUncheckSavedJob(sj);
    });
  },
  formatSalary(salary) {
    function formatLongSalary(value) {
      if (value >= 10000) {
        const thousands = Math.floor(value / 1000);
        const hundreds = Math.round((value % 1000) / 100);

        return hundreds > 0 ? `${thousands}K${hundreds}` : `${thousands}K`;
      }
      return value;
    }

    if (salary) {
      return `${
        salary.min === salary.max
          ? formatLongSalary(salary.min)
          : formatLongSalary(salary.min) + " - " + formatLongSalary(salary.max)
      } ${salary.currency}`;
    }
  },
  scrollUp() {
    window.scrollTo({ top: 0, behavior: "smooth" });
  },
  toShortDate(dateString) {
    const date = new Date(dateString);
    return date.toLocaleDateString("ru-RU", {
      day: "numeric",
      month: "numeric",
      year: "numeric",
    });
  },
};
